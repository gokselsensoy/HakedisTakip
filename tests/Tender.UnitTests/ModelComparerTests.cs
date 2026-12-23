using Modules.Takeoff.Contracts;
using Modules.Tender.Checks;
using Modules.Tender.Reading;

namespace Tender.UnitTests;

public class ModelComparerTests
{
    [Theory]
    [InlineData(100, 105, ComparisonStatus.Match, 5)]
    [InlineData(100, 105.1, ComparisonStatus.TenderLower, 5.1)]
    [InlineData(100, 95, ComparisonStatus.Match, -5)]
    [InlineData(100, 80, ComparisonStatus.TenderHigher, -20)]
    public void Fark_toleransa_gore_siniflanir(decimal tender, decimal model, ComparisonStatus status, decimal percent)
    {
        var row = Single([Item("15.150.1006", tender)], Model(("15.150.1006", "m³", model)));
        Assert.Equal((status, model - tender, percent), (row.Status, row.Difference, row.DifferencePercent));
    }

    [Fact]
    public void Tutar_farki_once_teklif_sonra_liste_fiyatiyla_hesaplanir()
    {
        var model = Model(("15.150.1006", "m³", 120));
        Assert.Equal(20 * 3000m, Single([Item("15.150.1006", 100, offer: 3000)], model).AmountDifference);
        Assert.Equal(20 * 10m, Single([Item("15.150.1006", 100)], model).AmountDifference);
        // İki bölümde iki ayrı fiyat: tek bir tutar söylenemez.
        Assert.Null(Single([Item("15.150.1006", 60, offer: 3000), Item("15.150.1006", 40, offer: 3500)], model).AmountDifference);
    }

    [Fact]
    public void Tekrarlanan_poz_ve_birden_cok_model_toplanir()
    {
        var row = Single([Item("15.150.1006", 60), Item("15.150. 1006", 40)], Model(("15.150.1006", "m³", 70)), Model(("15.150.1006", "m³", 30)));
        Assert.Equal((100m, 100m, ComparisonStatus.Match), (row.TenderQuantity, row.ModelQuantity, row.Status));
    }

    [Theory]
    [InlineData("kg", 1500, ComparisonStatus.Match, 1500.0)] // ton → kg çevrilir
    [InlineData("ton", 1.5, ComparisonStatus.Match, 1.5)]
    [InlineData("m²", 1.5, ComparisonStatus.NotComparable, null)]
    public void Birim_cevrilir_veya_karsilastirilmaz(string unit, decimal tender, ComparisonStatus status, double? model)
    {
        var row = Single([Item("15.160.1004", tender, unit)], Model(("15.160.1004", "ton", 1.5m)));
        Assert.Equal((status, (decimal?)model), (row.Status, row.ModelQuantity));
        // Liste fiyatı ton içindir; kg cetvelinde kullanılmaz.
        Assert.Equal(unit == "ton" ? 10m : null, row.UnitPrice);
        Assert.Equal(status == ComparisonStatus.NotComparable, row.Note?.Contains("Birim farklı") == true);
    }

    [Fact]
    public void Tek_tarafta_olan_poz_ayrilir_ayni_gruptaki_poz_not_edilir()
    {
        var rows = ModelComparer.Compare([Item("15.160.1003", 4, "ton"), Item("15.120.1101", 50), Item("3", 1)],
            [Model(("15.160.1004", "ton", 5), ("15.220.1012", "m²", 30))], 5).Rows.ToDictionary(r => r.Label);
        Assert.Equal(ComparisonStatus.OnlyTender, rows["15.120.1101"].Status);
        Assert.Equal(ComparisonStatus.NotComparable, rows["Sıra 3"].Status);
        Assert.Contains("15.160.1003", rows["15.160.1004"].Note);
        Assert.Equal((ComparisonStatus.OnlyModel, null, 300m), (rows["15.220.1012"].Status, rows["15.220.1012"].Note, rows["15.220.1012"].AmountDifference));
    }

    [Fact]
    public void Okunamayan_miktar_karsilastirilmaz() =>
        Assert.Equal(ComparisonStatus.NotComparable, Single([Item("15.150.1006", null)], Model(("15.150.1006", "m³", 5))).Status);

    [Fact]
    public void Miktari_alinamayan_poz_modelde_yok_sayilmaz()
    {
        var none = Model() with { IncompletePozCodes = ["15.180.1003"] };
        var row = Single([Item("15.180.1003", 680, "m²")], none);
        Assert.Equal((ComparisonStatus.NotComparable, null), (row.Status, row.ModelQuantity));

        var partial = Model(("15.150.1006", "m³", 100)) with { IncompletePozCodes = ["15.150.1006"] };
        Assert.Contains("eksik", Single([Item("15.150.1006", 100)], partial).Note);
    }

    private static ComparisonRow Single(CheckedItem[] items, params ModelQuantities[] models) => Assert.Single(ModelComparer.Compare(items, models, 5).Rows);

    private static CheckedItem Item(string code, decimal? quantity, string unit = "m³", decimal? offer = null) =>
        new(new BidItem(1, null, code, "İş", unit, "", quantity, false, null, null, null, 0, true), false, offer, null);

    private static ModelQuantities Model(params (string Code, string Unit, decimal Quantity)[] rows) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Statik", "Rev A", 10, 2, 1, true, rows.Select(r => new PozQuantity(r.Code, "Tanım", r.Unit, r.Quantity, 10)).ToList(), []);
}
