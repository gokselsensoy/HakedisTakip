using Modules.Takeoff.Contracts;
using Modules.Tender.Reading;
using SharedKernel;

namespace Modules.Tender.Checks;

/// <summary>Cetveldeki miktarın modele göre durumu. TenderHigher: cetvel modelden fazla; TenderLower: cetvel modelden az.</summary>
public enum ComparisonStatus { TenderLower, TenderHigher, OnlyModel, NotComparable, Match, OnlyTender }

/// <param name="Difference">Model − cetvel, cetvelin biriminde.</param>
/// <param name="DifferencePercent">Farkın cetvel miktarına oranı.</param>
/// <param name="AmountDifference">Fark × teklif fiyatı; teklif yoksa birim fiyat listesindeki fiyat.</param>
/// <param name="Note">Neden karşılaştırılamadığı veya benzer poz uyarısı.</param>
public record ComparisonRow(
    string Label, string Name, string Unit, decimal? TenderQuantity, decimal? ModelQuantity, decimal? Difference, decimal? DifferencePercent,
    decimal? UnitPrice, decimal? AmountDifference, ComparisonStatus Status, string? Note);

public record ComparedModel(Guid RevisionId, string Model, string Revision, int ElementCount, int UnmappedCount, int WarningCount, bool HasGeometry);

public record ModelComparison(decimal TolerancePercent, IReadOnlyList<ComparedModel> Models, IReadOnlyList<ComparisonRow> Rows);

/// <summary>
/// İdarenin cetvelindeki miktarları modelden çıkan metrajla poz numarasına göre karşılaştırır.
/// Poz numarası farklı olan işler eşleştirilmez; aynı gruptaki ihtimaller yalnız not olarak gösterilir.
/// </summary>
public static class ModelComparer
{
    private const string IncompleteNote = "Bu poza bağlı bazı elemanların miktarı alınamadı; model miktarı eksik.";

    public static ModelComparison Compare(IReadOnlyList<CheckedItem> items, IReadOnlyList<ModelQuantities> models, decimal tolerancePercent)
    {
        // Aynı poz birden çok modelde (statik, mimari) olabilir; miktarları toplanır.
        var modelled = models.SelectMany(m => m.Quantities).GroupBy(q => Normalize(q.PozCode)).ToDictionary(g => g.Key, g => g.ToList());
        var incomplete = models.SelectMany(m => m.IncompletePozCodes).Select(Normalize).ToHashSet();
        var rows = items.Where(i => i.Item.PozCode is not null).GroupBy(i => Normalize(i.Item.PozCode!))
            .Select(g => Row(g.Key, g.ToList(), modelled.GetValueOrDefault(g.Key), incomplete.Contains(g.Key), tolerancePercent)).ToList();
        rows.AddRange(items.Where(i => i.Item.PozCode is null)
            .Select(i => new ComparisonRow(i.Item.Label, i.Item.Name, i.Item.Unit, i.Item.IsPercent ? null : i.Item.Quantity, null, null, null, null, null,
                ComparisonStatus.NotComparable, "Cetvelde poz numarası yok.")));

        var inTender = rows.Select(r => r.Label).ToHashSet();
        var onlyTender = rows.Where(r => r.Status == ComparisonStatus.OnlyTender).ToList();
        rows.AddRange(modelled.Where(m => !inTender.Contains(m.Key)).Select(m => OnlyInModel(m.Key, m.Value, incomplete.Contains(m.Key), onlyTender)));

        return new(tolerancePercent,
            models.Select(m => new ComparedModel(m.RevisionId, m.Model, m.Revision, m.ElementCount, m.UnmappedCount, m.WarningCount, m.HasGeometry)).ToList(),
            rows.OrderBy(r => r.Status).ThenByDescending(r => Math.Abs(r.AmountDifference ?? 0)).ThenBy(r => r.Label, StringComparer.Ordinal).ToList());
    }

    private static ComparisonRow Row(string code, List<CheckedItem> items, List<PozQuantity>? modelled, bool incomplete, decimal tolerance)
    {
        var first = items[0].Item;
        var units = items.Select(i => MeasureUnit.Normalize(i.Item.Unit)).Distinct().ToList();
        var unit = units[0];
        var readable = units.Count == 1 && items.All(i => i.Item is { IsPercent: false, Quantity: > 0 });
        decimal? tender = readable ? items.Sum(i => i.Item.Quantity!.Value) : null;
        ComparisonRow Result(ComparisonStatus status, decimal? model = null, string? note = null) =>
            new(code, first.Name, unit, tender, model, null, null, null, null, status, note);

        if (modelled is null)
            return incomplete
                ? Result(ComparisonStatus.NotComparable, note: "Modelde bu poza bağlı eleman var ama miktarı alınamadı (ölçü yok veya birimi uymuyor).")
                : Result(ComparisonStatus.OnlyTender);
        if (tender is not { } quantity)
            return Result(ComparisonStatus.NotComparable, note: units.Count > 1 ? $"Cetvelde birden çok birim var: {string.Join(", ", units)}." : "Cetveldeki miktar okunamadı veya sıfır.");
        if (Sum(modelled, unit) is not { } model)
            return Result(ComparisonStatus.NotComparable, note:
                $"Birim farklı: cetvelde {(unit.Length == 0 ? "yazılmamış" : unit)}, modelde {string.Join(", ", modelled.Select(m => $"{m.Quantity.ToString("#,##0.###", Text.Turkish)} {m.Unit}"))}.");

        var difference = model - quantity;
        var percent = difference / quantity * 100;
        // Aynı poza iki yerde farklı fiyat verildiyse farkın hangi fiyattan olacağı belli değildir.
        var offers = items.Select(i => i.OfferUnitPrice).Distinct().ToList();
        var price = offers.Count > 1 ? null : offers[0] ?? ListPrice(modelled, unit);
        var status = Math.Abs(percent) <= tolerance ? ComparisonStatus.Match : difference > 0 ? ComparisonStatus.TenderLower : ComparisonStatus.TenderHigher;
        return new(code, first.Name, unit, quantity, model, difference, Math.Round(percent, 1, MidpointRounding.AwayFromZero), price, Amount(difference, price), status,
            incomplete ? IncompleteNote : null);
    }

    private static ComparisonRow OnlyInModel(string code, List<PozQuantity> modelled, bool incomplete, List<ComparisonRow> onlyTender)
    {
        var unit = MeasureUnit.Normalize(modelled[0].Unit);
        var quantity = Sum(modelled, unit);
        var price = ListPrice(modelled, unit);
        // "15.160.1004" için cetvelde "15.160.1003" varsa aynı iş başka numarayla yazılmış olabilir.
        var similar = PozCode.TryParse(code, out var poz) && poz.IsStandard
            ? onlyTender.Where(r => r.Unit == unit && r.Label.StartsWith(code[..7], StringComparison.Ordinal)).Select(r => r.Label).ToList() : [];
        return new(code, modelled.Select(m => m.Description).FirstOrDefault(d => d is not null) ?? code, unit, null, quantity, quantity, null,
            price, quantity is { } q ? Amount(q, price) : null, ComparisonStatus.OnlyModel,
            similar.Count > 0 ? $"Aynı grupta cetvelde {string.Join(", ", similar)} var; aynı iş olabilir." : incomplete ? IncompleteNote : null);
    }

    /// <summary>Miktarları verilen birimde toplar; çevrilemeyen birim varsa null.</summary>
    private static decimal? Sum(List<PozQuantity> quantities, string unit)
    {
        decimal total = 0;
        foreach (var q in quantities)
            switch (MeasureUnit.Normalize(q.Unit), unit)
            {
                case var (from, to) when from == to: total += q.Quantity; break;
                case ("ton", "kg"): total += q.Quantity * 1000; break;
                case ("kg", "ton"): total += q.Quantity / 1000; break;
                default: return null;
            }
        return total;
    }

    /// <summary>Liste fiyatı kendi birimi içindir; cetvelin birimi farklıysa kullanılmaz.</summary>
    private static decimal? ListPrice(List<PozQuantity> modelled, string unit) =>
        modelled.FirstOrDefault(m => MeasureUnit.Normalize(m.Unit) == unit && m.UnitPrice is not null)?.UnitPrice;

    private static decimal? Amount(decimal quantity, decimal? price) =>
        price is { } p ? Math.Round(quantity * p, 2, MidpointRounding.AwayFromZero) : null;

    internal static string Normalize(string code) => PozCode.TryParse(code, out var poz) ? poz.Value : code;
}
