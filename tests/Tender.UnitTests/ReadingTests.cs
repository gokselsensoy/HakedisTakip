using Modules.Tender.Checks;
using Modules.Tender.Contracts;
using Modules.Tender.Features;
using Modules.Tender.Reading;
using SharedKernel;

namespace Tender.UnitTests;

public class ReadingTests
{
    [Fact]
    public void Bozuk_kodlanmis_turkce_harfler_ve_kontrol_karakterleri_duzeltilir() =>
        Assert.Equal("İşin başlama Şekli", PdfReader.Clean("ĠĢin baĢlama\0 ġekli"));

    [Theory]
    [InlineData("mtül", "m")]
    [InlineData("m^2", "m²")]
    [InlineData("adt", "adet")]
    public void Cetvellerdeki_birim_yazimlari_taninir(string text, string unit)
    {
        Assert.True(MeasureUnit.IsKnown(text));
        Assert.Equal(unit, MeasureUnit.Normalize(text));
    }

    [Fact]
    public void Kisa_sira_numarasi_poz_sayilmaz()
    {
        Assert.Equal((null, "Sıra 7"), (Item("7", 1, 1).Item.PozCode, Item("7", 1, 1).Item.Label));
        Assert.Equal("MSB.611/A", Item("MSB.611/A", 1, 1).Item.PozCode);
    }

    [Fact]
    public void Ayni_fiyatli_tekrar_eden_poz_birlesir_farkli_fiyatli_olan_ayrilir()
    {
        var items = SendToContractCommandHandler.ContractItems([Item("15.1.1", 10, 5), Item("15.1.1", 7, 5), Item("15.1.1", 3, 6), Item("15.2.2", 1, null)]);
        Assert.Equal([("15.1.1", 17m, 5m), ("15.1.1 (2)", 3m, 6m)], items.Select(i => (i.Code, i.Quantity, i.UnitPrice)));
    }

    private static CheckedItem Item(string code, decimal quantity, decimal? price) =>
        new(new BidItem(1, null, code, "İş", "m²", "", quantity, false, null, null, null, 1, true), false, price, price * quantity);
}
