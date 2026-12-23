namespace Addins.Revit;

// Sunucunun JSON sözleşmesinin eklentide kullanılan kısmı. Sunucu projelerine referans verilmez: eklenti Revit'in içine
// yüklenir ve .NET 8 ister. Uyum, eklentinin istemcisini gerçek API'ye bağlayan entegrasyon testiyle korunur.

public record LiveElement(
    string GlobalId, string IfcClass, string? PredefinedType, string? Name, string? TypeName, string? Storey, decimal? StoreyElevation,
    IReadOnlyList<string> Materials, string? ClassificationCode, IReadOnlyDictionary<string, decimal> Quantities);

public record TenderSummary(Guid Id, string ProjectName, string Name, DateOnly PriceDate);

public enum ComparisonStatus { TenderLower, TenderHigher, OnlyModel, NotComparable, Match, OnlyTender }

public record ComparisonRow(
    string Label, string Name, string Unit, decimal? TenderQuantity, decimal? ModelQuantity, decimal? Difference, decimal? DifferencePercent,
    decimal? UnitPrice, decimal? AmountDifference, ComparisonStatus Status, string? Note);

public record ModelComparison(decimal TolerancePercent, IReadOnlyList<ComparisonRow> Rows);

public record ElementResult(string GlobalId, IReadOnlyList<string> PozCodes, bool IsUnmapped, IReadOnlyList<string> Issues);

public record LiveComparison(ModelComparison Comparison, IReadOnlyList<ElementResult> Elements);
