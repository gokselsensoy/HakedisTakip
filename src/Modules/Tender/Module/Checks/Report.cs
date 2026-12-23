using Modules.Tender.Reading;

namespace Modules.Tender.Checks;

public enum Severity { Error, Warning, Info }

public enum FindingCategory { Schedule, Catalog, Tariff, Clause, Offer }

/// <summary>Kontrolün bulduğu bir uyumsuzluk. Tespit eder, ne yapılacağına karar vermez.</summary>
/// <param name="Rule">Kural kodu; docs/ihale-kontrolleri.md'de kaynağıyla açıklanır.</param>
public record Finding(string Rule, Severity Severity, FindingCategory Category, string Title, string Detail, IReadOnlyList<SourceQuote> Sources);

/// <param name="Page">PDF sayfası veya Excel satırı.</param>
/// <param name="Quote">Belgede aynen geçen metin.</param>
public record SourceQuote(Guid DocumentId, string Document, int Page, string Quote);

/// <summary>Fiyat dışı unsur: kalemin toplam teklife oranı bu aralıktaysa puan alınır.</summary>
/// <param name="Item">Cetveldeki poz veya sıra numarası.</param>
public record NonPriceBand(string Item, decimal MinPercent, decimal MaxPercent, decimal Points);

public record DocumentInput(Guid Id, string Name, bool IsOffer, DocumentContent Content);

/// <summary>İdarenin cetvelindeki bir kalem ve varsa firmanın teklifi.</summary>
public record CheckedItem(BidItem Item, bool HasTariff, decimal? OfferUnitPrice, decimal? OfferAmount);

public record DocumentField(Guid DocumentId, string Document, TenderField Field);

public record OfferSummary(decimal CalculatedTotal, decimal? DeclaredTotal, IReadOnlyList<BandResult> Bands);

public record BandResult(NonPriceBand Band, string ItemName, decimal? Percent, bool InBand);

public record TenderReport(
    IReadOnlyList<CheckedItem> Items, IReadOnlyList<DocumentField> Fields, IReadOnlyList<Finding> Findings, OfferSummary? Offer, bool TariffsFound);
