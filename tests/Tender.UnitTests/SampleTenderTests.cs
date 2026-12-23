using Modules.Catalog.Contracts;
using Modules.Tender.Checks;
using Modules.Tender.Reading;

namespace Tender.UnitTests;

/// <summary>datasets/ihale'deki hayali ihale, dosyadan bulguya kadar uçtan uca okunur. Konan hatalar README'de listelidir.</summary>
public class SampleTenderTests
{
    private static readonly DocumentInput Schedule = Read("teklif-cetveli.pdf"), Tender = Read("ihale-dokumani.pdf");
    private static readonly Dictionary<string, CatalogPrice> Catalog = new()
    {
        ["15.185.1005"] = new("15.185.1005", "Çelik borudan kalıp iskelesi, 0-4 m", "m³", 48, "Liste", new(2026, 1, 1))
    };

    [Fact]
    public void Konan_hatalarin_hepsi_bulunur_baska_hata_bulunmaz()
    {
        var report = TenderChecker.Check([Schedule, Tender, Read("teklif-hatali.xlsx", isOffer: true)], Catalog, [new("15.150.1006", 15, 20, 3), new("15.180.1003", 10, 15, 2)]);
        Assert.Equal(12, report.Items.Count);
        Assert.Equal(
        [
            "C4 Sıra numarası atlanmış: 6",
            "F1 15.150.1006: çarpım hatası",
            "F2 Teklif toplamı yanlış",
            "F3 15.270.1009: birim fiyat yazılmamış",
            "F4 15.220.1012: miktar değişmiş",
            "F8 15.180.1003: fiyat dışı unsur oranı bandın dışında",
            "K1 15.185.1005: birim, birim fiyat listesinden farklı",
            "K3 11 poz birim fiyat listesinde yok",
            "M1 Fiyat farkı: belgeler çelişiyor",
            "M2 Benzer iş tanımı boş",
            "T1 15.250.1111: tarifi bulunamadı",
            "T2 15.341.1003: tarifi var, cetvelde yok",
            "T3 15.185.1005: birim tarifle uyuşmuyor"
        ], report.Findings.Select(f => $"{f.Rule} {f.Title}").Order(StringComparer.Ordinal));
        Assert.All(report.Findings.Where(f => f.Rule is not ("F2" or "K3")), f => Assert.NotEmpty(f.Sources));
    }

    [Fact]
    public void Dogru_teklifte_teklif_bulgusu_yoktur_ve_toplam_tutar()
    {
        var report = TenderChecker.Check([Schedule, Tender, Read("teklif-dogru.xlsx", isOffer: true)], Catalog, []);
        Assert.DoesNotContain(report.Findings, f => f.Category == FindingCategory.Offer);
        Assert.Equal(report.Offer!.DeclaredTotal, report.Offer.CalculatedTotal);
        Assert.All(report.Items, i => Assert.True(i.OfferUnitPrice > 0));
    }

    [Theory]
    [InlineData("bid-type", "Birim fiyat")]
    [InlineData("bid-validity", "90 gün")]
    [InlineData("bid-bond", "% 3")]
    [InlineData("performance-bond", "% 6")]
    [InlineData("threshold-n", "1,2")]
    [InlineData("duration", "240 gün")]
    [InlineData("delay-penalty", "% 0,06")]
    [InlineData("penalty-cap", "% 15")]
    [InlineData("payment", "30 + 15 gün")]
    [InlineData("experience", "% 60")]
    [InlineData("advance", "Yok")]
    [InlineData("similar-work", null)]
    public void Sartname_bilgisi_alintisiyla_okunur(string key, string? value)
    {
        var field = TenderChecker.Check([Tender], Catalog, []).Fields.First(f => f.Field.Key == key).Field;
        Assert.Equal((value is null ? FieldStatus.Blank : FieldStatus.Found, value), (field.Status, field.Value));
        // Alıntı, gösterilen sayfada aynen geçer.
        var page = string.Join(" ", Tender.Content.Pages.Single(p => p.Number == field.Page).Lines);
        Assert.Contains(field.Quote!, page);
    }

    private static DocumentInput Read(string name, bool isOffer = false)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "ihale", name));
        return new(Guid.NewGuid(), name, isOffer, name.EndsWith(".pdf") ? PdfReader.Read(stream) : ExcelScheduleReader.Read(stream, name));
    }
}
