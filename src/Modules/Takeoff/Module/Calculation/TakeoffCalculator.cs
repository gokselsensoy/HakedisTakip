using Modules.Catalog.Contracts;
using Modules.Takeoff.Domain;
using SharedKernel;

namespace Modules.Takeoff.Calculation;

public enum MappingLayer { None, Classification, Rule, Type, Excluded }

/// <summary>Miktarın geldiği yer: modele yazılmış miktar kümesi, geometri hesabı veya oran.</summary>
public enum QuantitySource { Model, Geometry, Ratio }

public enum IssueKind { MissingQuantity, UnitMismatch, MissingPrice, Deviation, OpenGeometry, LayeredVolume, InconsistentQuantity }

public record TakeoffLine(string PozCode, QuantityBasis Basis, string Unit, decimal Quantity, QuantitySource Source);

/// <param name="PozCode">Yalnız satırı metraja alınamayan pozda dolu.</param>
public record TakeoffIssue(IssueKind Kind, string Message, string? PozCode = null);

public record ElementTakeoff(ModelElement Element, MappingLayer Layer, IReadOnlyList<TakeoffLine> Lines, IReadOnlyList<TakeoffIssue> Issues);

public record PozTotal(string PozCode, string? Description, string Unit, decimal Quantity, decimal? UnitPrice, decimal? Amount);

public record TakeoffResult(IReadOnlyList<ElementTakeoff> Elements, IReadOnlyList<PozTotal> Totals)
{
    /// <summary>Fiyatı bulunamayan pozlar toplama girmez.</summary>
    public decimal TotalAmount => Totals.Sum(t => t.Amount ?? 0);
}

/// <summary>
/// Elemanları pozlara bağlar ve miktarları hesaplar. Öncelik: tipe özel kullanıcı eşlemesi → modeldeki sınıflandırma kodu → genel kurallar.
/// Miktar eleman bazında 3 haneye yuvarlanır; poz miktarı yuvarlanmış satırların toplamıdır, elle kontrol edilebilir.
/// </summary>
public class TakeoffCalculator(
    IEnumerable<MappingRule> rules, MeasurementRules measurement, IReadOnlyDictionary<string, CatalogPrice> prices)
{
    private readonly ILookup<(string? Class, string Type), MappingRule> _typeRules =
        rules.Where(r => r.TypeName is not null).ToLookup(r => (r.IfcClass, r.TypeName!));
    private readonly MappingRule[] _generalRules = rules.Where(r => r.TypeName is null).ToArray();

    /// <summary>Hesapta gerekebilecek bütün poz numaraları; fiyatları önceden okumak için.</summary>
    public static IReadOnlyCollection<string> PozCodes(IEnumerable<MappingRule> rules, IEnumerable<ModelElement> elements) =>
        rules.Select(r => r.PozCode).Concat(elements.Select(e => StandardCode(e.ClassificationCode))).OfType<string>().ToHashSet();

    public TakeoffResult Calculate(IEnumerable<ModelElement> elements)
    {
        var result = elements.Select(Calculate).ToList();
        var totals = result.SelectMany(e => e.Lines)
            .GroupBy(l => l.PozCode)
            .Select(g =>
            {
                var quantity = g.Sum(l => l.Quantity);
                var price = prices.GetValueOrDefault(g.Key);
                return new PozTotal(g.Key, price?.Description, g.First().Unit, quantity, price?.UnitPrice, Amount(quantity, price?.UnitPrice));
            })
            .OrderBy(t => t.PozCode, StringComparer.Ordinal)
            .ToList();
        return new(result, totals);
    }

    public static decimal? Amount(decimal quantity, decimal? unitPrice) =>
        unitPrice is { } price ? Math.Round(quantity * price, 2, MidpointRounding.AwayFromZero) : null;

    private ElementTakeoff Calculate(ModelElement element)
    {
        var issues = new List<TakeoffIssue>();
        CheckGeometry(element, issues);
        var (layer, mappings) = Map(element);
        var lines = new List<TakeoffLine>();
        foreach (var (pozCode, basis, factor) in mappings)
            if (Measure(element, pozCode, basis, factor, issues) is { } line)
                lines.Add(line);
        return new(element, layer, lines, issues);
    }

    private (MappingLayer Layer, IReadOnlyList<(string PozCode, QuantityBasis Basis, decimal Factor)> Mappings) Map(ModelElement e)
    {
        var learned = _typeRules[(e.IfcClass, e.TypeName)].ToList();
        if (learned.Count > 0)
        {
            var mapped = learned.Where(r => r.PozCode is not null).Select(r => (r.PozCode!, r.Basis, r.Factor)).ToList();
            return (mapped.Count > 0 ? MappingLayer.Type : MappingLayer.Excluded, mapped);
        }

        if (StandardCode(e.ClassificationCode) is { } code && prices.TryGetValue(code, out var price) && BasisOf(e, price.Unit) is { } basis)
            return (MappingLayer.Classification, [(code, basis, 1)]);

        // Aynı ölçü için birden çok kural uyuyorsa en çok koşulu olan kazanır ("C30 kolon", "kolon"un önüne geçer).
        var general = _generalRules.Where(r => Matches(r, e)).GroupBy(r => r.Basis)
            .SelectMany(g => g.Where(r => Specificity(r) == g.Max(Specificity)))
            .Select(r => (r.PozCode!, r.Basis, r.Factor)).Distinct().ToList();
        return (general.Count > 0 ? MappingLayer.Rule : MappingLayer.None, general);
    }

    /// <summary>Yalnız ÇŞB düzenindeki kod poz sayılır; Uniclass gibi başka sınıflandırmalar atlanır.</summary>
    private static string? StandardCode(string? code) => PozCode.TryParse(code, out var poz) && poz.IsStandard ? poz.Value : null;

    /// <summary>Kalıp ve donatı yalnız beton sınıfı bilinen elemana uygulanır; aksi halde tuğla duvar da eşleşirdi.</summary>
    private static bool Matches(MappingRule rule, ModelElement e) =>
        (e.ConcreteClass is not null || rule.Basis is not (QuantityBasis.FormworkArea or QuantityBasis.RebarWeight)) &&
        Is(rule.IfcClass, e.IfcClass) && Is(rule.PredefinedType, e.PredefinedType) && Is(rule.ConcreteClass, e.ConcreteClass) &&
        (rule.MaterialContains is null || e.Materials?.Contains(rule.MaterialContains, StringComparison.OrdinalIgnoreCase) == true);

    private static bool Is(string? expected, string? actual) =>
        expected is null || string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);

    private static int Specificity(MappingRule r) =>
        new[] { r.IfcClass, r.PredefinedType, r.ConcreteClass, r.MaterialContains }.Count(c => c is not null);

    private static QuantityBasis? BasisOf(ModelElement e, string unit) => MeasureUnit.Normalize(unit) switch
    {
        "m³" => QuantityBasis.Volume,
        "m²" => e.IfcClass is "IfcSlab" or "IfcCovering" or "IfcRoof" ? QuantityBasis.PlanArea : QuantityBasis.SideArea,
        "m" => QuantityBasis.Length,
        "adet" => QuantityBasis.Count,
        "ton" or "kg" => QuantityBasis.RebarWeight,
        _ => null
    };

    private static string UnitOf(QuantityBasis basis) => basis switch
    {
        QuantityBasis.Volume => "m³",
        QuantityBasis.SideArea or QuantityBasis.PlanArea or QuantityBasis.FormworkArea => "m²",
        QuantityBasis.Length => "m",
        QuantityBasis.Count => "adet",
        _ => "ton"
    };

    private TakeoffLine? Measure(ModelElement e, string pozCode, QuantityBasis basis, decimal factor, List<TakeoffIssue> issues)
    {
        var (value, source) = Quantity(e, basis);
        if (basis == QuantityBasis.PlanArea && HasImpossibleNetArea(e))
            issues.Add(new(IssueKind.InconsistentQuantity, FormattableString.Invariant(
                $"Modeldeki net alan ({e.Quantities.Find("NetArea"):0.##} m²) brüt alandan ({e.Quantities.Find("GrossArea"):0.##} m²) büyük; net alan kullanılmadı.")));
        if (value is not { } quantity)
        {
            issues.Add(new(IssueKind.MissingQuantity, $"{pozCode}: {Label(basis)} ne modelde ne geometride bulundu.", pozCode));
            return null;
        }

        var unit = UnitOf(basis);
        if (prices.TryGetValue(pozCode, out var price))
        {
            var pozUnit = MeasureUnit.Normalize(price.Unit);
            if (unit == "ton" && pozUnit == "kg") (quantity, unit) = (quantity * 1000, "kg");
            if (unit != pozUnit)
            {
                issues.Add(new(IssueKind.UnitMismatch, $"{pozCode} pozunun birimi {pozUnit}, eşlenen ölçü {unit}. Satır metraja alınmadı.", pozCode));
                return null;
            }
        }
        else issues.Add(new(IssueKind.MissingPrice, $"{pozCode} pozu bu tarihte geçerli birim fiyat listesinde yok."));

        // Çarpan verilmişse katmanın payı zaten hesaba katılmıştır.
        if (basis == QuantityBasis.Volume && factor == 1 && e.Materials?.Contains(ModelElement.MaterialSeparator) == true)
            issues.Add(new(IssueKind.LayeredVolume,
                $"{pozCode}: hacim bütün katmanları içerir ({e.Materials}). Yalnız bir katman ödenecekse tip eşlemesinde çarpan verin."));

        return new(pozCode, basis, unit, Math.Round(quantity * factor, 3, MidpointRounding.AwayFromZero), source);
    }

    private (decimal? Value, QuantitySource Source) Quantity(ModelElement e, QuantityBasis basis)
    {
        switch (basis)
        {
            case QuantityBasis.Volume:
                return First(e.Quantities.Find("NetVolume"), e.Geometry?.Volume, e.Quantities.Find("GrossVolume"));
            case QuantityBasis.SideArea:
                var (area, source) = First(e.Quantities.Find("NetSideArea"), e.Geometry?.SideArea, e.Quantities.Find("GrossSideArea"));
                // Eşiğin altındaki boşluklar düşülmez: net alana geri eklenir.
                return (area + (e.Geometry?.OpeningAreas.Where(a => a <= measurement.WallOpeningThreshold).Sum() ?? 0), source);
            case QuantityBasis.PlanArea:
                return First(HasImpossibleNetArea(e) ? null : e.Quantities.Find("NetArea"), e.Geometry?.TopArea, e.Quantities.Find("GrossArea"));
            case QuantityBasis.FormworkArea:
                return (Formwork(e), QuantitySource.Geometry);
            case QuantityBasis.Length:
                return (e.Quantities.Find("Length"), QuantitySource.Model);
            case QuantityBasis.Count:
                return (1, QuantitySource.Model);
            default:
                return (Quantity(e, QuantityBasis.Volume).Value * RebarRatio(e.IfcClass) / 1000, QuantitySource.Ratio);
        }

        static (decimal?, QuantitySource) First(decimal? model, decimal? geometry, decimal? fallback) =>
            geometry is not null && (model is null || IsUnitError(model.Value, geometry.Value))
                ? (geometry, QuantitySource.Geometry) : (model ?? fallback, QuantitySource.Model);
    }

    /// <summary>
    /// On kattan büyük fark ölçü farkı değil birim hatasıdır: bazı Revit çıktılarında hacim mm³ sayısıyla ama m³ birimiyle yazılıdır.
    /// </summary>
    private static bool IsUnitError(decimal model, decimal geometry) =>
        geometry > 0 && (model > geometry * 10 || model < geometry / 10);

    /// <summary>Net alan brütten büyük olamaz. Bazı Revit çıktılarında NetArea bütün yüzeylerin toplamıdır.</summary>
    private static bool HasImpossibleNetArea(ModelElement e) =>
        e.Quantities.Find("NetArea") is { } net && e.Quantities.Find("GrossArea") is { } gross && net > gross * 1.001m;

    private decimal? Formwork(ModelElement e)
    {
        if (e.Geometry is not { FormworkArea: { } net } g) return null;
        return measurement.DeductFormworkContact ? net : g.SurfaceArea - g.TopArea - (e.IfcClass == "IfcFooting" ? g.BottomArea : 0);
    }

    private decimal RebarRatio(string ifcClass) => ifcClass switch
    {
        "IfcFooting" => measurement.Rebar.Footing,
        "IfcColumn" => measurement.Rebar.Column,
        "IfcBeam" => measurement.Rebar.Beam,
        "IfcSlab" => measurement.Rebar.Slab,
        "IfcWall" => measurement.Rebar.Wall,
        _ => measurement.Rebar.Other
    };

    private void CheckGeometry(ModelElement e, List<TakeoffIssue> issues)
    {
        if (e.Geometry is not { } geometry) return;
        if (!geometry.IsClosed)
            issues.Add(new(IssueKind.OpenGeometry, "Elemanın yüzeyi kapalı değil; geometriden hacim hesaplanamadı."));
        if (e.Quantities.Find("NetVolume") is { } model && geometry.Volume is > 0 and { } computed)
        {
            var percent = Math.Abs(model - computed) / computed * 100;
            if (IsUnitError(model, computed))
                issues.Add(new(IssueKind.InconsistentQuantity, FormattableString.Invariant(
                    $"Modele yazılı hacim ({model:0.###} m³) birim hatası içeriyor; geometriden hesaplanan {computed:0.###} m³ kullanıldı.")));
            else if (percent > measurement.DeviationTolerancePercent)
                issues.Add(new(IssueKind.Deviation,
                    FormattableString.Invariant($"Modele yazılı hacim {model:0.###} m³, geometriden hesaplanan {computed:0.###} m³ (fark %{percent:0.#}).")));
        }
    }

    private static string Label(QuantityBasis basis) => basis switch
    {
        QuantityBasis.Volume or QuantityBasis.RebarWeight => "hacim",
        QuantityBasis.SideArea => "yüzey alanı",
        QuantityBasis.PlanArea => "plan alanı",
        QuantityBasis.FormworkArea => "kalıp alanı",
        QuantityBasis.Length => "uzunluk",
        _ => "adet"
    };
}

internal static class QuantityDictionaryExtensions
{
    public static decimal? Find(this IReadOnlyDictionary<string, decimal> quantities, string name) =>
        quantities.TryGetValue(name, out var value) ? value : null;
}
