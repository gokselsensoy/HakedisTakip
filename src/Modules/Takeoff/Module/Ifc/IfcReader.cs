using Modules.Takeoff.Domain;
using System.Text;
using System.Text.RegularExpressions;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace Modules.Takeoff.Ifc;

public record IfcContent(string Schema, List<ModelElement> Elements);

/// <summary>Yüklenen dosya IFC olarak okunamadı; yeniden denemek sonucu değiştirmez.</summary>
public class InvalidIfcException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// IFC2x3 ve IFC4 dosyasından yapı elemanlarını okur: kat, tip, malzeme, beton sınıfı, sınıflandırma ve miktar kümeleri.
/// IFC4.3 de açılır ama yol/altyapı elemanları okunmaz. Geometri hesaplanmaz.
/// </summary>
public static partial class IfcReader
{
    public static IfcContent Read(Stream content)
    {
        EnsureComplete(content);
        try
        {
            using var model = MemoryModel.OpenReadStep21(content, (ReportProgressDelegate?)null);
            // Ters ilişkiler önbelleğe alınmazsa her eleman için bütün model taranır.
            using var cache = model.BeginInverseCaching();
            var units = Units.Of(model);
            var elements = model.Instances.OfType<IIfcElement>()
                .Where(e => e is not (IIfcFeatureElement or IIfcVirtualElement or IIfcElementComponent))
                .Select(e => Read(e, units))
                .DistinctBy(e => e.GlobalId) // aynı kimlik iki kez kullanılmışsa ilki alınır
                .ToList();
            if (elements.Count == 0) throw new InvalidIfcException("Dosyada yapı elemanı bulunamadı.");
            return new(model.SchemaVersion.ToString().ToUpperInvariant(), elements);
        }
        catch (Exception ex) when (ex is not (InvalidIfcException or OutOfMemoryException or OperationCanceledException))
        {
            throw new InvalidIfcException("Dosya geçerli bir IFC (STEP) dosyası olarak okunamadı.", ex);
        }
    }

    /// <summary>Yarım inmiş dosyayı okuyucu hata vermeden açar ve eksik metraj çıkardı; bitiş satırı aranır.</summary>
    private static void EnsureComplete(Stream content)
    {
        var tail = new byte[Math.Min(content.Length, 1024)];
        content.Seek(-tail.Length, SeekOrigin.End);
        content.ReadExactly(tail);
        content.Position = 0;
        if (!Encoding.ASCII.GetString(tail).Contains("END-ISO-10303-21"))
            throw new InvalidIfcException("Dosya geçerli bir IFC (STEP) dosyası değil veya yarım kalmış.");
    }

    private static ModelElement Read(IIfcElement e, Units units)
    {
        var type = e.IsTypedBy.FirstOrDefault()?.RelatingType;
        var properties = PropertySets(e).Concat(type?.HasPropertySets.AsEnumerable() ?? []).ToList();
        var materials = Materials(e) is { Count: > 0 } own ? own : type is null ? [] : Materials(type);
        var storey = StoreyOf(e);
        var typeName = type?.Name?.ToString() ?? e.ObjectType?.ToString() ?? string.Empty;

        return new ModelElement
        {
            GlobalId = e.GlobalId.ToString()!,
            IfcClass = e.ExpressType.ExpressName.Replace("StandardCase", null),
            PredefinedType = PredefinedType(e) ?? (type is null ? null : PredefinedType(type)),
            Name = Limit(e.Name?.ToString()),
            TypeName = Limit(typeName)!,
            Storey = Limit(storey?.Name?.ToString()),
            StoreyElevation = storey?.Elevation is { } elevation ? Round((double)elevation * units.Length) : null,
            Materials = Limit(materials.Count > 0 ? string.Join(ModelElement.MaterialSeparator, materials) : null),
            ConcreteClass = ConcreteClass(properties, materials, typeName),
            ClassificationCode = Limit(ClassificationCode(e) ?? (type is null ? null : ClassificationCode(type))),
            Quantities = Quantities(properties, units)
        };
    }

    private static IEnumerable<IIfcPropertySetDefinition> PropertySets(IIfcObject o) =>
        o.IsDefinedBy.SelectMany(r => r.RelatingPropertyDefinition?.PropertySetDefinitions ?? []);

    private static IIfcBuildingStorey? StoreyOf(IIfcObjectDefinition o)
    {
        // Merdiven kolu gibi parçalar kata doğrudan değil, üst eleman üzerinden bağlıdır.
        for (var (current, depth) = (o, 0); current is not null && depth < 10; current = current.Decomposes.FirstOrDefault()?.RelatingObject, depth++)
        {
            if (current is IIfcBuildingStorey storey) return storey;
            if (current is IIfcElement element && element.ContainedInStructure.FirstOrDefault()?.RelatingStructure is { } structure)
                return structure as IIfcBuildingStorey ?? structure.Decomposes.FirstOrDefault()?.RelatingObject as IIfcBuildingStorey;
        }
        return null;
    }

    private static string? PredefinedType(IPersistEntity e)
    {
        var value = e.ExpressType.Properties.Values.FirstOrDefault(p => p.Name == "PredefinedType")?.PropertyInfo.GetValue(e)?.ToString();
        return value is null or "NOTDEFINED" ? null : value;
    }

    private static List<string> Materials(IIfcDefinitionSelect o)
    {
        IEnumerable<IIfcRelAssociates> associations = o switch
        {
            IIfcObjectDefinition d => d.HasAssociations,
            _ => []
        };
        return associations.OfType<IIfcRelAssociatesMaterial>().SelectMany(r => Names(r.RelatingMaterial))
            .Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!).Distinct().Order(StringComparer.Ordinal).ToList();

        static IEnumerable<string?> Names(IIfcMaterialSelect? select) => select switch
        {
            IIfcMaterial m => [m.Name.ToString()],
            IIfcMaterialList l => l.Materials.Select(m => m.Name.ToString()),
            IIfcMaterialLayerSetUsage u => Names(u.ForLayerSet),
            IIfcMaterialLayerSet s => s.MaterialLayers.Select(l => l.Material?.Name.ToString()),
            IIfcMaterialLayer l => [l.Material?.Name.ToString()],
            IIfcMaterialProfileSetUsage u => Names(u.ForProfileSet),
            IIfcMaterialProfileSet s => s.MaterialProfiles.Select(p => p.Material?.Name.ToString()),
            IIfcMaterialConstituentSet s => s.MaterialConstituents.Select(c => c.Material?.Name.ToString()),
            _ => []
        };
    }

    private static string? ClassificationCode(IIfcObjectDefinition o) =>
        o.HasAssociations.OfType<IIfcRelAssociatesClassification>()
            .Select(r => (r.RelatingClassification as IIfcClassificationReference)?.Identification?.ToString())
            .FirstOrDefault(code => !string.IsNullOrWhiteSpace(code));

    // ---------------------------------------------------------------- Beton sınıfı

    /// <summary>TS EN 206: silindir / küp dayanımı. Modelde çoğu zaman yalnız ilki yazılır ("C30").</summary>
    private static readonly Dictionary<int, int> CubeStrength = new()
        { [12] = 15, [16] = 20, [20] = 25, [25] = 30, [30] = 37, [35] = 45, [40] = 50, [45] = 55, [50] = 60 };

    private static string? ConcreteClass(IEnumerable<IIfcPropertySetDefinition> sets, IEnumerable<string> materials, string typeName)
    {
        var property = sets.OfType<IIfcPropertySet>().Where(s => s.Name?.ToString() == "Pset_ConcreteElementGeneral")
            .SelectMany(s => s.HasProperties).OfType<IIfcPropertySingleValue>()
            .FirstOrDefault(p => p.Name.ToString() is "StrengthClass" or "ConcreteGrade")?.NominalValue?.ToString();
        return ConcreteClass([property, .. materials, typeName]);
    }

    /// <summary>Beton sınıfı yazan ilk metinden okunur.</summary>
    internal static string? ConcreteClass(IEnumerable<string?> texts) => texts.Select(ParseConcreteClass).FirstOrDefault(c => c is not null);

    internal static string? ParseConcreteClass(string? text)
    {
        var match = ConcretePattern().Match(text ?? string.Empty);
        if (!match.Success) match = ConcreteStrengthPattern().Match(text ?? string.Empty);
        return match.Success && int.Parse(match.Groups[1].Value) is var cylinder && CubeStrength.TryGetValue(cylinder, out var cube)
            ? $"C{cylinder}/{cube}" : null;
    }

    [GeneratedRegex(@"(?<![A-Za-z0-9])C\s?(\d{2})(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex ConcretePattern();

    /// <summary>Revit kitaplığı sınıfı silindir dayanımıyla yazar: "Concrete - Cast-in-Place Concrete - 35 MPa".</summary>
    [GeneratedRegex(@"(?:concrete|beton).*?(?<!\d)(\d{2})\s?MPa", RegexOptions.IgnoreCase)]
    private static partial Regex ConcreteStrengthPattern();

    // ---------------------------------------------------------------- Miktarlar

    private static Dictionary<string, decimal> Quantities(IEnumerable<IIfcPropertySetDefinition> sets, Units units)
    {
        var result = new Dictionary<string, decimal>();
        // Standart kümeler (Qto_*, Revit'te BaseQuantities) programlara özel kümelerin önüne geçer.
        foreach (var set in sets.OfType<IIfcElementQuantity>().OrderBy(s => s.Name?.ToString() is { } n && (n.StartsWith("Qto_") || n == "BaseQuantities") ? 0 : 1))
            foreach (var quantity in set.Quantities)
            {
                double? value = quantity switch
                {
                    IIfcQuantityLength q => (double)q.LengthValue * units.Scale(q.Unit, 1),
                    IIfcQuantityArea q => (double)q.AreaValue * units.Scale(q.Unit, 2),
                    IIfcQuantityVolume q => (double)q.VolumeValue * units.Scale(q.Unit, 3),
                    _ => null
                };
                // Sıfır, "hesaplanmadı" anlamında yazılan yaygın bir değerdir; miktar yok sayılır.
                if (value is > 0 and < 1e12) result.TryAdd(quantity.Name.ToString()!, Round(value.Value));
            }
        return result;
    }

    private static decimal Round(double value) => Math.Round((decimal)value, 6, MidpointRounding.AwayFromZero);

    private static string? Limit(string? text) => text?.Length > ModelElement.TextMaxLength ? text[..ModelElement.TextMaxLength] : text;

    /// <summary>Proje birimlerini metre, m² ve m³'e çeviren çarpanlar.</summary>
    private sealed record Units(double Length, double Area, double Volume)
    {
        public static Units Of(IModel model)
        {
            var units = model.Instances.OfType<IIfcProject>().FirstOrDefault()?.UnitsInContext?.Units.OfType<IIfcNamedUnit>().ToList() ?? [];
            double Find(IfcUnitEnum type, int power) => units.FirstOrDefault(u => u.UnitType == type) is { } unit ? Factor(unit, power) : 1;
            return new(Find(IfcUnitEnum.LENGTHUNIT, 1), Find(IfcUnitEnum.AREAUNIT, 2), Find(IfcUnitEnum.VOLUMEUNIT, 3));
        }

        public double Scale(IIfcNamedUnit? own, int power) =>
            own is not null ? Factor(own, power) : power switch { 1 => Length, 2 => Area, _ => Volume };

        private static double Factor(IIfcNamedUnit unit, int power) => unit switch
        {
            // Önek temel birime uygulanır: MILLI SQUARE_METRE = mm².
            IIfcSIUnit si => Math.Pow(Prefix(si.Prefix), power),
            IIfcConversionBasedUnit c => Convert.ToDouble(c.ConversionFactor.ValueComponent.Value)
                                         * (c.ConversionFactor.UnitComponent is IIfcNamedUnit inner ? Factor(inner, power) : 1),
            _ => 1
        };

        private static double Prefix(IfcSIPrefix? prefix) => prefix switch
        {
            null => 1,
            IfcSIPrefix.KILO => 1e3,
            IfcSIPrefix.HECTO => 1e2,
            IfcSIPrefix.DECA => 10,
            IfcSIPrefix.DECI => 0.1,
            IfcSIPrefix.CENTI => 0.01,
            IfcSIPrefix.MILLI => 0.001,
            IfcSIPrefix.MICRO => 1e-6,
            _ => throw new InvalidIfcException($"Desteklenmeyen birim öneki: {prefix}")
        };
    }
}
