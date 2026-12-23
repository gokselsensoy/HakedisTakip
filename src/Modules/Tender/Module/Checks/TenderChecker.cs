using Modules.Catalog.Contracts;
using Modules.Tender.Reading;
using System.Globalization;

namespace Modules.Tender.Checks;

/// <summary>
/// İhale belgelerini ve fiyatlanmış teklifi birbiriyle karşılaştırır. Saf fonksiyondur: aynı girdi her zaman aynı bulguları verir,
/// yapay zekâ kullanılmaz. Her bulgu sayfa ve alıntı taşır.
/// </summary>
internal sealed class TenderChecker
{
    private const double SameNameSimilarity = 0.85;
    private const double DifferentNameSimilarity = 0.34;
    /// <summary>Kamu İhale Genel Tebliği 16.5.3: toplamın binde birini aşmayan yazılım yuvarlaması düzeltilebilir.</summary>
    private const decimal RoundingTolerance = 0.001m;

    private readonly List<Finding> _findings = [];
    private readonly List<DocumentInput> _tenderDocuments;
    private readonly DocumentInput? _offer;
    private readonly DocumentInput? _scheduleDocument;
    private readonly List<BidItem> _schedule;

    private TenderChecker(IReadOnlyList<DocumentInput> documents)
    {
        _tenderDocuments = documents.Where(d => !d.IsOffer).ToList();
        _offer = documents.LastOrDefault(d => d.IsOffer);
        _scheduleDocument = _tenderDocuments.Where(d => d.Content.Items.Count > 0)
            .OrderByDescending(d => d.Content.Items.Count(i => i.IsBid)).ThenByDescending(d => d.Content.Items.Count).FirstOrDefault();
        _schedule = _scheduleDocument is null ? [] : ScheduleOf(_scheduleDocument.Content);
    }

    /// <summary>Fiyat sütunlu tablolar cetveldir; yoksa (cetvel yalnız şartnameye eklenmişse) ilk miktar tablosu.</summary>
    internal static List<BidItem> ScheduleOf(DocumentContent content) => content.Items.Any(i => i.IsBid)
        ? content.Items.Where(i => i.IsBid).ToList()
        : content.Items.Where(i => i.Table == content.Items[0].Table).ToList();

    public static TenderReport Check(
        IReadOnlyList<DocumentInput> documents, IReadOnlyDictionary<string, CatalogPrice> catalog, IReadOnlyList<NonPriceBand> bands)
    {
        var checker = new TenderChecker(documents);
        checker.CheckDocuments();
        checker.CheckSchedule();
        checker.CheckRepeatedTables();
        checker.CheckCatalog(catalog);
        var (covered, tariffsFound) = checker.CheckTariffs();
        var fields = checker.CheckFields();
        var (offers, summary) = checker.CheckOffer(bands);

        var items = checker._schedule.Select(i => new CheckedItem(i, covered.Contains(i), offers.GetValueOrDefault(i)?.UnitPrice, offers.GetValueOrDefault(i)?.Amount)).ToList();
        return new(items, fields, checker._findings.OrderBy(f => f.Severity).ThenBy(f => f.Category).ToList(), summary, tariffsFound);
    }

    // --- BELGELER ---

    private void CheckDocuments()
    {
        foreach (var document in _tenderDocuments.Where(d => d.Content.UnreadablePages.Count > 0))
            Add("B1", Severity.Warning, FindingCategory.Schedule, $"{document.Name}: {document.Content.UnreadablePages.Count} sayfa okunamadı",
                $"Metin içermeyen (taranmış) sayfalar kontrol edilmedi: {Pages(document.Content.UnreadablePages)}. Bu sayfaları kendiniz inceleyin.");
        if (_tenderDocuments.Count > 0 && _schedule.Count == 0)
            Add("B2", Severity.Warning, FindingCategory.Schedule, "Birim fiyat teklif cetveli bulunamadı",
                "Yüklenen belgelerde çizgili bir cetvel tablosu yok. Cetveli Excel olarak yükleyin.");
    }

    // --- CETVEL ---

    private void CheckSchedule()
    {
        foreach (var item in _schedule)
        {
            if (item.Quantity is null)
                Add("C1", Severity.Error, FindingCategory.Schedule, $"{item.Label}: miktar okunamadı",
                    item.RawQuantity.Length == 0 ? "Miktar hücresi boş." : $"Miktar hücresinde \"{item.RawQuantity}\" yazıyor.", Row(item));
            else if (item.Quantity <= 0)
                Add("C2", Severity.Error, FindingCategory.Schedule, $"{item.Label}: miktar sıfır", "Miktarı sıfır olan kaleme tutar oluşmaz.", Row(item));
            if (item.Unit.Length == 0)
                Add("C3", Severity.Warning, FindingCategory.Schedule, $"{item.Label}: birim yazılmamış", "Fiyatın hangi birim için verileceği belli değil.", Row(item));
        }

        foreach (var table in _schedule.GroupBy(i => i.Table))
        {
            var numbers = table.Select(i => int.TryParse(i.No, out var n) ? n : (int?)null).ToList();
            if (numbers.All(n => n is not null))
            {
                var present = numbers.Select(n => n!.Value).ToHashSet();
                var gaps = Enumerable.Range(1, present.Max()).Where(n => !present.Contains(n)).ToList();
                if (gaps.Count > 0)
                    Add("C4", Severity.Error, FindingCategory.Schedule, $"Sıra numarası atlanmış: {string.Join(", ", gaps.Take(10))}",
                        "Bu satırlar cetvelde yok veya okunamadı. Cetveli gözle kontrol edin.", Row(table.First()));
            }
            foreach (var same in table.Where(i => !i.IsPercent).GroupBy(ItemKey).Where(g => g.Count() > 1))
                Add("C5", Severity.Warning, FindingCategory.Schedule, $"{same.First().Label}: aynı tabloda {same.Count()} kez",
                    $"Miktarlar: {string.Join("; ", same.Select(i => $"{Number(i.Quantity)} {i.Unit}"))}. Mükerrer olabilir ya da farklı yerlere ait olabilir.", same.Select(Row).ToArray());
        }

        // Aynı poz farklı bölümlerde olağandır; ama birimi değişmemelidir.
        foreach (var same in _schedule.Where(i => i.PozCode is not null && i.Unit.Length > 0 && !i.IsPercent).GroupBy(ItemKey).Where(g => g.Select(i => i.Unit).Distinct().Count() > 1))
            Add("C6", Severity.Warning, FindingCategory.Schedule, $"{same.First().Label}: farklı birimlerle geçiyor",
                $"Aynı poz numarası {string.Join(" ve ", same.Select(i => i.Unit).Distinct())} birimleriyle kullanılmış.", same.DistinctBy(i => i.Unit).Select(Row).ToArray());
    }

    /// <summary>Aynı liste şartnameye ve sözleşme tasarısına ayrı ayrı eklenir; miktarları aynı olmalıdır.</summary>
    private void CheckRepeatedTables()
    {
        var tables = _tenderDocuments.SelectMany(d => d.Content.Items.GroupBy(i => i.Table).Select(t => (Document: d, Items: t.ToList())))
            .Where(t => !(t.Document == _scheduleDocument && _schedule.Contains(t.Items[0]))).ToList();
        foreach (var (document, items) in tables)
        {
            var other = items.GroupBy(ItemKey).ToDictionary(g => g.Key, g => g.First());
            var pairs = _schedule.DistinctBy(ItemKey).Where(i => other.ContainsKey(ItemKey(i))).Select(i => (Main: i, Copy: other[ItemKey(i)])).ToList();
            if (pairs.Count < Math.Max(1, _schedule.Count / 2)) continue; // başka bir liste (ör. malzeme listesi)
            foreach (var (main, copy) in pairs)
                if (copy.Quantity is not null && main.Quantity is not null && copy.Quantity != main.Quantity || copy.Unit.Length > 0 && copy.Unit != main.Unit)
                    Add("C7", Severity.Error, FindingCategory.Schedule, $"{main.Label}: miktar belgeler arasında farklı",
                        $"Cetvelde {Number(main.Quantity)} {main.Unit}, diğer listede {Number(copy.Quantity)} {copy.Unit}.", Row(main), Row(copy, document));
        }
    }

    // --- BİRİM FİYAT LİSTESİ ---

    private void CheckCatalog(IReadOnlyDictionary<string, CatalogPrice> catalog)
    {
        if (catalog.Count == 0) return;
        var unknown = new List<BidItem>();
        foreach (var item in _schedule.Where(i => SharedKernel.PozCode.TryParse(i.PozCode, out var c) && c.IsStandard).DistinctBy(ItemKey))
        {
            if (!catalog.TryGetValue(item.PozCode!.Replace(" ", ""), out var price)) { unknown.Add(item); continue; }
            if (item.Unit.Length > 0 && SharedKernel.MeasureUnit.Normalize(price.Unit) != item.Unit)
                Add("K1", Severity.Warning, FindingCategory.Catalog, $"{item.Label}: birim, birim fiyat listesinden farklı",
                    $"Cetvelde {item.Unit}, \"{price.BookName}\" listesinde {price.Unit}. Rayiç alırken birimi çevirin.", Row(item));
            if (Text.Similarity(item.Name, price.Description, stem: 4) < DifferentNameSimilarity)
                Add("K2", Severity.Info, FindingCategory.Catalog, $"{item.Label}: tanım, birim fiyat listesinden farklı",
                    $"Listede bu poz: \"{price.Description}\".", Row(item));
        }
        if (unknown.Count > 0)
            Add("K3", Severity.Info, FindingCategory.Catalog, $"{unknown.Count} poz birim fiyat listesinde yok",
                $"{string.Join(", ", unknown.Take(15).Select(i => i.PozCode))}. Poz kaldırılmış, numarası değişmiş veya liste eksik olabilir.", unknown.Take(3).Select(Row).ToArray());
    }

    // --- TARİFLER ---

    private (HashSet<BidItem> Covered, bool Found) CheckTariffs()
    {
        var covered = new HashSet<BidItem>();
        var tariffs = _tenderDocuments.SelectMany(d => TariffReader.Read(d.Content, _schedule).Select(t => (Document: d, Tariff: t))).ToList();
        // Birkaç poza metin içinde değinilmesi tarif bölümü olduğu anlamına gelmez.
        var coded = _schedule.Where(i => i.PozCode is not null).ToList();
        if (coded.Count < 3 || coded.Count(i => tariffs.Any(t => t.Tariff.Covers(Text.Key(i.PozCode!)))) < coded.Count / 3) return (covered, false);

        SourceQuote Quote((DocumentInput Document, Tariff Tariff) t) => new(t.Document.Id, t.Document.Name, t.Tariff.Page, t.Tariff.Quote);
        var extra = tariffs.Where(t => !coded.Any(i => t.Tariff.Covers(Text.Key(i.PozCode!)))).DistinctBy(t => t.Tariff.Key).ToList();

        foreach (var same in coded.GroupBy(i => Text.Key(i.PozCode!)))
        {
            var item = same.First();
            var matches = tariffs.Where(t => t.Tariff.Key == same.Key).ToList();
            if (matches.Count == 0) matches = tariffs.Where(t => t.Tariff.Covers(same.Key)).ToList();
            if (matches.Count == 0)
            {
                var similar = extra.Where(t => Text.Similarity(t.Tariff.Name, item.Name) >= SameNameSimilarity && Text.Tokens(item.Name).Count > 1).ToList();
                Add("T1", Severity.Warning, FindingCategory.Tariff, $"{item.Label}: tarifi bulunamadı",
                    similar.Count > 0
                        ? $"Aynı adlı tarif {similar[0].Tariff.Code} numarasıyla var; numaralardan biri yanlış olabilir."
                        : "Fiyata neyin dahil olduğu bu numarayla tarif edilmemiş. Başka bir başlık altında olabilir; yoksa idareye sorun.",
                    [Row(item), .. similar.Take(1).Select(Quote)]);
                continue;
            }
            covered.UnionWith(same);

            // Aynı pozun farklı yerlerde (tarif, mahal listesi) farklı birimleri olabilir; biri uyuyorsa sorun yok.
            var units = matches.Where(t => t.Tariff.Unit is not null).ToList();
            foreach (var wrong in same.Where(i => i.Unit.Length > 0 && !i.IsPercent && units.Count > 0 && units.All(t => t.Tariff.Unit != i.Unit)).DistinctBy(i => i.Unit))
                Add("T3", Severity.Error, FindingCategory.Tariff, $"{wrong.Label}: birim tarifle uyuşmuyor",
                    $"Cetvelde {wrong.Unit}, tarifte ölçü {units[0].Tariff.Unit}. Fiyatı hangi birime göre vereceğinizi netleştirin.", Row(wrong), Quote(units[0]));

            var exact = matches.Where(t => t.Tariff.Key == same.Key).ToList();
            if (exact.Count > 0 && Text.Tokens(item.Name).Count > 1 && exact.All(t => Text.Similarity(t.Tariff.Name, item.Name, stem: 4) < DifferentNameSimilarity))
                Add("T4", Severity.Info, FindingCategory.Tariff, $"{item.Label}: tanım tarifteki adla uyuşmuyor",
                    "Numara aynı, iş tanımı farklı görünüyor.", Row(item), Quote(exact[0]));
        }

        foreach (var t in extra)
            Add("T2", Severity.Warning, FindingCategory.Tariff, $"{t.Tariff.Code}: tarifi var, cetvelde yok",
                "Bu iş isteniyor ama fiyat verilecek satırı yok olabilir. İşin başka bir kalemin fiyatına dahil olup olmadığını kontrol edin.", Quote(t));
        return (covered, true);
    }

    // --- ŞARTNAME ALANLARI ---

    private static readonly HashSet<string> Comparable =
        ["bid-type", "performance-bond", "price-adjustment", "advance", "duration", "subcontracting", "delay-penalty", "penalty-cap", "warranty", "threshold-n"];

    private List<DocumentField> CheckFields()
    {
        var fields = _tenderDocuments.SelectMany(d => FieldReader.Read(ClauseReader.Read(d.Content.Pages)).Select(f => new DocumentField(d.Id, d.Name, f))).ToList();
        foreach (var same in fields.Where(f => f.Field.Status == FieldStatus.Found && Comparable.Contains(f.Field.Key)).GroupBy(f => f.Field.Key))
        {
            var values = same.DistinctBy(f => Canonical(f.Field.Value!)).ToList();
            if (values.Count > 1)
                Add("M1", Severity.Error, FindingCategory.Clause, $"{values[0].Field.Label}: belgeler çelişiyor",
                    $"{string.Join("; ", values.Select(v => $"{PartName(v.Field.Part)} madde {v.Field.Clause}: {v.Field.Value}"))}. Teklif vermeden idareden açıklama isteyin.",
                    values.Select(v => new SourceQuote(v.DocumentId, v.Document, v.Field.Page!.Value, v.Field.Quote!)).ToArray());
        }
        foreach (var blank in fields.Where(f => f.Field is { Status: FieldStatus.Blank, Key: "similar-work" }))
            Add("M2", Severity.Warning, FindingCategory.Clause, "Benzer iş tanımı boş",
                "İdare benzer işi tanımlamamış; iş deneyim belgenizin kabul edileceği belli değil.",
                new SourceQuote(blank.DocumentId, blank.Document, blank.Field.Page!.Value, blank.Field.Quote!));

        // Bir belgede bulunan alan, diğer belgede "bulunamadı" diye tekrar gösterilmez.
        var found = fields.Where(f => f.Field.Status != FieldStatus.NotFound).Select(f => f.Field.Key).ToHashSet();
        return fields.Where(f => f.Field.Status != FieldStatus.NotFound || found.Add(f.Field.Key)).ToList();
    }

    private static string Canonical(string value) =>
        decimal.TryParse(value.TrimStart('%', ' '), NumberStyles.Number, Text.Turkish, out var number) ? number.ToString("0.####", CultureInfo.InvariantCulture) : value;

    // --- TEKLİF ---

    private (Dictionary<BidItem, BidItem> Offers, OfferSummary? Summary) CheckOffer(IReadOnlyList<NonPriceBand> bands)
    {
        var offers = new Dictionary<BidItem, BidItem>(ReferenceEqualityComparer.Instance);
        if (_offer is null) return (offers, null);
        var offered = ScheduleOfOffer(_offer.Content);
        Match(offered, offers);

        foreach (var item in _schedule)
        {
            if (!offers.TryGetValue(item, out var offer))
            {
                Add("F6", Severity.Error, FindingCategory.Offer, $"{item.Label}: teklifte yok", "İdarenin cetvelindeki bu kaleme fiyat verilmemiş.", Row(item));
                continue;
            }
            if (offer.Quantity != item.Quantity)
                Add("F4", Severity.Error, FindingCategory.Offer, $"{item.Label}: miktar değişmiş",
                    $"İdarenin cetvelinde {Number(item.Quantity)}, teklifte {Number(offer.Quantity)}. İdarenin belirlediği miktar değiştirilemez.", Row(item), Row(offer, _offer));
            if (offer.Unit != item.Unit)
                Add("F5", Severity.Error, FindingCategory.Offer, $"{item.Label}: birim değişmiş",
                    $"İdarenin cetvelinde {item.Unit}, teklifte {offer.Unit}.", Row(item), Row(offer, _offer));
        }
        foreach (var extra in offered.Except(offers.Values, ReferenceEqualityComparer.Instance).Cast<BidItem>())
            Add("F7", Severity.Error, FindingCategory.Offer, $"{extra.Label}: idarenin cetvelinde yok", "Teklife fazladan satır eklenmiş.", Row(extra, _offer));

        decimal calculated = 0;
        foreach (var offer in offered)
        {
            if (offer.UnitPrice is not > 0)
            {
                Add("F3", Severity.Error, FindingCategory.Offer, $"{offer.Label}: birim fiyat yazılmamış", "Bütün kalemlere fiyat verilmelidir.", Row(offer, _offer));
                continue;
            }
            var amount = Round((offer.Quantity ?? 0) * offer.UnitPrice.Value);
            calculated += amount;
            if (offer.Amount is { } written && Round(written) != amount)
                Add("F1", Severity.Error, FindingCategory.Offer, $"{offer.Label}: çarpım hatası",
                    $"{Number(offer.Quantity)} × {Money(offer.UnitPrice)} = {Money(amount)}, teklifte {Money(written)} yazıyor (fark {Money(written - amount)}).", Row(offer, _offer));
        }

        var declared = _offer.Content.DeclaredTotal;
        if (declared is { } total && Round(total) != calculated)
        {
            var difference = Math.Abs(total - calculated);
            Add("F2", Severity.Error, FindingCategory.Offer, "Teklif toplamı yanlış",
                $"Kalemlerin toplamı {Money(calculated)}, teklifte {Money(total)} yazıyor (fark {Money(difference)}). " +
                (difference <= calculated * RoundingTolerance
                    ? "Fark toplamın binde birinden küçük; yalnız yazılım yuvarlamasından doğduysa ve sıralamayı değiştirmiyorsa idare düzeltebilir."
                    : "Çarpım ve toplam hatası olan teklif düzeltilmeden değerlendirme dışı bırakılır."));
        }

        return (offers, new(calculated, declared, bands.Select(b => CheckBand(b, offered, calculated)).ToList()));
    }

    private BandResult CheckBand(NonPriceBand band, List<BidItem> offered, decimal total)
    {
        var key = Text.Key(band.Item);
        var items = offered.Where(o => o.PozCode is not null && Text.Key(o.PozCode) == key).ToList();
        if (items.Count == 0) items = offered.Where(o => o.No is not null && Text.Key(o.No) == key).ToList();
        if (items.Count == 0 || total == 0)
        {
            Add("F9", Severity.Warning, FindingCategory.Offer, $"Fiyat dışı unsur: {band.Item} teklifte bulunamadı", "Poz veya sıra numarasını kontrol edin.");
            return new(band, "", null, false);
        }
        // İlanlarda oran virgülden sonra iki hane ile hesaplanır ve yuvarlanmaz.
        var percent = Math.Truncate(items.Sum(i => Round((i.Quantity ?? 0) * (i.UnitPrice ?? 0))) / total * 10_000) / 100;
        var inBand = percent >= band.MinPercent && percent <= band.MaxPercent;
        if (!inBand)
            Add("F8", Severity.Warning, FindingCategory.Offer, $"{items[0].Label}: fiyat dışı unsur oranı bandın dışında",
                $"Kalemin teklif içindeki payı % {Number(percent)}; istenen aralık % {Number(band.MinPercent)} – % {Number(band.MaxPercent)}. Bu haliyle {Number(band.Points)} puan alınamaz.",
                Row(items[0], _offer!));
        return new(band, items[0].Name, percent, inBand);
    }

    private static List<BidItem> ScheduleOfOffer(DocumentContent content) => content.Items.Count == 0 ? [] : ScheduleOf(content);

    /// <summary>Önce poz ve miktarı aynı olanlar, sonra yalnız pozu aynı olanlar eşlenir; aynı poz birkaç bölümde geçebilir.</summary>
    private void Match(List<BidItem> offered, Dictionary<BidItem, BidItem> offers)
    {
        var left = new List<BidItem>(offered);
        Func<BidItem, BidItem, bool>[] rules =
        [
            (a, b) => ItemKey(a) == ItemKey(b) && a.Quantity == b.Quantity,
            (a, b) => ItemKey(a) == ItemKey(b),
            (a, b) => a.No is not null && a.No == b.No && Text.Similarity(a.Name, b.Name) >= 0.5,
            (a, b) => Text.Key(a.Name) == Text.Key(b.Name)
        ];
        foreach (var rule in rules)
        foreach (var item in _schedule.Where(i => !offers.ContainsKey(i)))
            if (left.FindIndex(o => rule(item, o)) is >= 0 and var index)
            {
                offers[item] = left[index];
                left.RemoveAt(index);
            }
    }

    // --- ORTAK ---

    /// <summary>Kendi numarası olmayan (yalnız sıra numaralı) kalemi adı tanımlar.</summary>
    private static string ItemKey(BidItem item) => Text.Key(item.PozCode ?? item.Name);

    private SourceQuote Row(BidItem item) => Row(item, _scheduleDocument!);

    private static SourceQuote Row(BidItem item, DocumentInput document) => new(document.Id, document.Name, item.Page,
        string.Join(" | ", new[] { item.No, item.Code, item.Name, item.Unit, item.RawQuantity }.Where(t => !string.IsNullOrEmpty(t))));

    private void Add(string rule, Severity severity, FindingCategory category, string title, string detail, params SourceQuote[] sources) =>
        _findings.Add(new(rule, severity, category, title, detail, sources));

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static string Number(decimal? value) => value?.ToString("#,##0.####", Text.Turkish) ?? "yok";
    private static string Money(decimal? value) => value?.ToString("#,##0.00", Text.Turkish) + " TL";
    private static string Pages(IReadOnlyList<int> pages) => string.Join(", ", pages.Take(20)) + (pages.Count > 20 ? "…" : "");
    private static string PartName(DocumentPart part) => part switch
    {
        DocumentPart.Specification => "İdari şartname", DocumentPart.Contract => "Sözleşme tasarısı", _ => "İlan"
    };
}
