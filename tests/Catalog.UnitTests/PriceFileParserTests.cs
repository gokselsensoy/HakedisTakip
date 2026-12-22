using ClosedXML.Excel;
using FluentValidation;
using Modules.Catalog.Features;
using System.Text;

namespace Catalog.UnitTests;

public class PriceFileParserTests
{
    private const string Header = "Poz No;Tanım;Birim;Birim Fiyat\n";

    private static IReadOnlyList<Modules.Catalog.Domain.PriceRow> Csv(string text) =>
        PriceFileParser.Parse(new MemoryStream(Encoding.UTF8.GetBytes(text)), "liste.csv");

    [Theory]
    [InlineData("3.200,50", 3200.50)]
    [InlineData("3.200", 3200)]        // Türkçe biçimde nokta binlik ayırıcıdır
    [InlineData("1.234.567,89", 1234567.89)]
    [InlineData("3200.50", 3200.50)]   // binlik ayırıcı olamaz, ondalık noktadır
    [InlineData("3200", 3200)]
    [InlineData("450,00 ₺", 450)]
    [InlineData("0,125", 0.13)]        // kuruşa, sıfırdan uzağa (ADR-007)
    public void Fiyat_bicimleri_okunur(string text, decimal expected) =>
        Assert.Equal(expected, Csv(Header + $"15.150.1005;Beton;m3;{text}").Single().UnitPrice);

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("fiyat yok")]
    public void Gecersiz_fiyat_satir_numarasiyla_reddedilir(string text)
    {
        var ex = Assert.Throws<ValidationException>(() => Csv(Header + $"15.150.1005;Beton;m3;{text}"));
        Assert.Equal("Satır 2", ex.Errors.Single().PropertyName);
    }

    [Fact]
    public void Sutunlar_sirasindan_degil_basligindan_bulunur_ve_birim_duzeltilir()
    {
        var row = Csv("Birim Fiyatı (TL),Ölçü Birimi,Sıra,Poz No,İşin Tanımı,Tanımı\n100,M3,1, 15.150.1005 ,x,\"Beton, C30\"").Single();
        Assert.Equal(("15.150.1005", "Beton, C30", "m³", 100m), (row.PozCode, row.Description, row.Unit, row.UnitPrice));
    }

    [Fact]
    public void Butun_hatalar_birlikte_bildirilir()
    {
        var ex = Assert.Throws<ValidationException>(() =>
            Csv(Header + "15.150.1005;Beton;m3;100\n15.150.1005;Beton;m3;100\n;Demir;ton;50\n\n15.1.1;;ton;50"));
        Assert.Equal(["Satır 3", "Satır 4", "Satır 6"], ex.Errors.Select(e => e.PropertyName));
        Assert.Contains("2. satırda", ex.Errors.First().ErrorMessage);
    }

    [Fact]
    public void Eksik_sutun_adiyla_bildirilir() =>
        Assert.Contains("Birim Fiyat", Assert.Throws<ValidationException>(() => Csv("Poz No;Tanım;Birim\n1;a;m")).Errors.Single().ErrorMessage);

    [Fact]
    public void Excel_sayisal_hucrenin_gorunen_degil_gercek_degeri_okunur()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet();
        sheet.Cell("B3").InsertData(new object[]
        {
            new object[] { "Poz No", "Tanım", "Birim", "Birim Fiyat" },
            new object[] { "15.160.1003", "Demir", "ton", 34500.75 }
        });
        sheet.Cell("E4").Style.NumberFormat.Format = "0";
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        Assert.Equal(34500.75m, PriceFileParser.Parse(stream, "liste.XLSX").Single().UnitPrice);
    }

    [Fact]
    public void Bozuk_excel_anlasilir_hata_verir() =>
        Assert.Throws<ValidationException>(() => PriceFileParser.Parse(new MemoryStream([1, 2, 3]), "bozuk.xlsx"));
}
