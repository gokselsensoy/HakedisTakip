using Modules.Tender.Checks;
using Modules.Tender.Reading;
using System.Text;

namespace Tender.UnitTests;

/// <summary>Teklife tek tek hata enjekte edilir; her biri kendi kuralıyla yakalanmalı, doğru teklifte bulgu çıkmamalıdır.</summary>
public class OfferCheckTests
{
    private const string Header = "Sıra No;Poz No;İşin Adı;Birim;Miktar;Birim Fiyat;Tutar\n";
    private static readonly string[] Rows =
        ["1;15.150.1006;C30/37 beton;m³;100;3.200,00;320.000,00", "2;15.180.1003;Kalıp;m²;250,5;560,00;140.280,00", "3;15.160.1003;Demir;ton;4;34.500,00;138.000,00"];
    private const string Total = ";;TOPLAM;;;;598.280,00";

    [Fact]
    public void Dogru_teklif_temizdir() => Assert.Empty(OfferFindings(Rows, Total));

    [Theory]
    [InlineData(1, "2;15.180.1003;Kalıp;m²;250,5;560,00;140.820,00", "F1")]
    [InlineData(1, "2;15.180.1003;Kalıp;m²;250,5;;", "F3")]
    [InlineData(1, "2;15.180.1003;Kalıp;m²;205,5;560,00;115.080,00", "F4")]
    [InlineData(1, "2;15.180.1003;Kalıp;m³;250,5;560,00;140.280,00", "F5")]
    [InlineData(1, "2;15.999.9999;Başka iş;adet;1;10,00;10,00", "F6")]
    [InlineData(1, "2;15.999.9999;Başka iş;adet;1;10,00;10,00", "F7")]
    public void Satir_hatasi_yakalanir(int row, string changed, string rule)
    {
        var rows = Rows.ToArray();
        rows[row] = changed;
        Assert.Contains(rule, OfferFindings(rows, Total).Select(f => f.Rule));
    }

    [Theory]
    [InlineData(";;TOPLAM;;;;598.280,50", "binde birinden küçük")]
    [InlineData(";;TOPLAM;;;;589.280,00", "değerlendirme dışı")]
    public void Toplam_hatasi_yakalanir(string total, string expected) =>
        Assert.Contains(expected, Assert.Single(OfferFindings(Rows, total), f => f.Rule == "F2").Detail);

    /// <summary>Oran virgülden sonra iki hanede kesilir: 320.000 / 598.280 = % 53,486… → 53,48.</summary>
    [Theory]
    [InlineData(53.48, 60, true)]
    [InlineData(53.49, 60, false)]
    public void Fiyat_disi_unsur_orani_yuvarlanmaz(double min, double max, bool inBand)
    {
        var report = Check(Rows, Total, new NonPriceBand("15.150.1006", (decimal)min, (decimal)max, 3));
        var band = Assert.Single(report.Offer!.Bands);
        Assert.Equal((53.48m, inBand), (band.Percent, band.InBand));
        Assert.Equal(inBand ? 0 : 1, report.Findings.Count(f => f.Rule == "F8"));
    }

    private static List<Finding> OfferFindings(string[] rows, string total) =>
        Check(rows, total).Findings.Where(f => f.Category == FindingCategory.Offer).ToList();

    private static TenderReport Check(string[] rows, string total, params NonPriceBand[] bands)
    {
        // İdarenin cetvelinde fiyat sütunları boştur.
        var schedule = Rows.Select(r => string.Join(';', r.Split(';')[..5]) + ";;").ToArray();
        return TenderChecker.Check([Read("cetvel.csv", schedule, null), Read("teklif.csv", rows, total)], new Dictionary<string, Modules.Catalog.Contracts.CatalogPrice>(), bands);
    }

    private static DocumentInput Read(string name, string[] rows, string? total)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Header + string.Join('\n', rows) + (total is null ? "" : "\n" + total)));
        return new(Guid.NewGuid(), name, total is not null, ExcelScheduleReader.Read(stream, name));
    }
}
