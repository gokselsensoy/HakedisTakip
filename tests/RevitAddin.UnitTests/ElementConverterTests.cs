using Addins.Revit;

namespace RevitAddin.UnitTests;

public class ElementConverterTests
{
    /// <summary>Beklenen değerler IfcOpenShell'in guid.compress işlevinden alındı.</summary>
    [Theory]
    [InlineData("00000000000000000000000000000000", "0000000000000000000000")]
    [InlineData("ffffffffffffffffffffffffffffffff", "3$$$$$$$$$$$$$$$$$$$$$")]
    [InlineData("0123456789abcdef0123456789abcdef", "018qLdYQlDxm4ZHMU9gytl")]
    [InlineData("7e2c1d5a9b3f4c6e8d0a1b2c3d4e5f60", "1_B1rQcpzCReqA6omzJbzW")]
    public void GlobalId_ifc_kuralina_gore_uretilir(string guid, string expected) => Assert.Equal(expected, IfcGuid.From(Guid.Parse(guid)));

    [Fact]
    public void Olculer_metreye_cevrilir_ve_tip_adi_ifc_ciktisindaki_gibi_yazilir()
    {
        var wall = Single(Element("OST_Walls") with { Volume = 100, Area = 200, Length = 10, Level = "Zemin", LevelElevation = -10 });
        Assert.Equal(("IfcWall", "Basic Wall:P20", "Basic Wall:P20:42", "Zemin", -3.048m), (wall.IfcClass, wall.TypeName, wall.Name, wall.Storey, wall.StoreyElevation));
        Assert.Equal(2.831685m, wall.Quantities["NetVolume"]);
        Assert.Equal(18.580608m, wall.Quantities["NetSideArea"]);
        Assert.Equal(3.048m, wall.Quantities["Length"]);
    }

    [Fact]
    public void Alan_doseme_ve_tavanda_plan_alanidir_catida_gonderilmez()
    {
        Assert.Contains("NetArea", Single(Element("OST_Floors") with { Area = 10 }).Quantities.Keys);
        Assert.Contains("NetArea", Single(Element("OST_Ceilings") with { Area = 10 }).Quantities.Keys);
        Assert.Empty(Single(Element("OST_Roofs") with { Area = 10 }).Quantities);
        Assert.Empty(Single(Element("OST_StructuralColumns") with { Area = 10, Materials = ["Beton"] }).Quantities);
    }

    [Fact]
    public void Hesaplanmamis_veya_bozuk_olcu_gonderilmez() =>
        Assert.Empty(Single(Element("OST_Walls") with { Volume = 0, Area = double.NaN, Length = double.PositiveInfinity }).Quantities);

    [Theory]
    [InlineData("IfcSlab.BaseSlab", "IfcSlab", "BASESLAB")]
    [InlineData("IfcWallType", "IfcWall", null)]
    [InlineData("IfcWallStandardCase", "IfcWall", null)]
    [InlineData("", "IfcSlab", null)]
    public void Kullanicinin_ifc_secimi_kategoriden_once_gelir(string chosen, string expected, string? predefined)
    {
        var element = Single(Element("OST_StructuralFoundation") with { IfcExportAs = chosen, Volume = 1 });
        Assert.Equal((expected, predefined), (element.IfcClass, element.PredefinedType));
    }

    [Fact]
    public void Gonderilmeyen_elemanlar_kategoriye_gore_sayilir()
    {
        var hidden = Element("OST_Walls") with { IfcExportAs = "DontExport" };
        var wall = Element("OST_Walls");
        var model = ElementConverter.Convert([wall, wall, hidden, Element("OST_Furniture"), Element("OST_Furniture")]);
        Assert.Single(model.Elements);
        Assert.Equal(42, model.ElementIds[model.Elements[0].GlobalId]);
        Assert.Equal((2, 2), (model.Skipped["OST_Walls"], model.Skipped["OST_Furniture"]));
    }

    [Fact]
    public void Satirdan_secilecek_elemanlar_bulunur()
    {
        var rows = new[] { "A", "B" }.Select(l => new ComparisonRow(l, "", "m³", 1, 1, 0, 0, null, null, ComparisonStatus.Match, null)).ToList();
        var selection = new ComparisonSelection(
            new(new(5, rows), [new("g1", ["A"], false, []), new("g2", ["A", "C"], false, []), new("g3", [], true, []), new("yok", ["A"], true, [])]),
            new Dictionary<string, long> { ["g1"] = 1, ["g2"] = 2, ["g3"] = 3 });
        Assert.Equal([1, 2], selection.ElementsOf(rows[0]));
        Assert.Empty(selection.ElementsOf(rows[1]));
        Assert.Equal([3], selection.Unmapped);
    }

    [Theory]
    [InlineData("15.150.1006", "B1010", "15.150.1006")]
    [InlineData("03 30 00", " 15.150.1006 ", "15.150.1006")]
    [InlineData("03 30 00", "B1010", null)]
    [InlineData(null, "", null)]
    public void Poz_yazildigi_parametreden_bulunur(string? keynote, string? assembly, string? expected) =>
        Assert.Equal(expected, ElementConverter.PozCodeOf(keynote, assembly));

    [Theory]
    [InlineData(null, "IfcFooting", null, "IfcSlab", "IfcFooting")]
    [InlineData(null, " ", null, "IfcSlab", "IfcSlab")]
    [InlineData(null, null, null, "", null)]
    [InlineData(false, "IfcFooting", true, null, "DontExport")]
    [InlineData(null, "IfcFooting", false, null, "DontExport")]
    [InlineData(true, null, false, "IfcSlab", "IfcSlab")]
    public void Ifc_aktarim_secimi_once_elemandan_okunur(bool? export, string? exportAs, bool? typeExport, string? typeAs, string? expected) =>
        Assert.Equal(expected, ElementConverter.IfcExportAs(export, exportAs, typeExport, typeAs));

    /// <summary>Beklenenler Revit 2027'nin kendi IFC çıktısından alındı (Snowdon Towers yapı ve mimari modelleri).</summary>
    [Fact]
    public void Temel_ve_capraz_revitin_ifc_ciktisindaki_sinifi_alir()
    {
        var foundation = Element("OST_StructuralFoundation") with { Volume = 10, Area = 40, Materials = ["Concrete"] };
        var pile = Single(foundation);
        Assert.Equal("IfcSlab", pile.IfcClass);
        // Kazığın alanı yüzey toplamıdır; plan alanı diye gönderilirse m² pozu şişer.
        Assert.DoesNotContain("NetArea", pile.Quantities.Keys);
        Assert.Equal("IfcFooting", Single(foundation with { IsWallFoundation = true }).IfcClass);
        Assert.Equal("IfcCurtainWall", Single(Element("OST_Walls") with { IsCurtainWall = true }).IfcClass);
        Assert.Equal("IfcMember", Single(Element("OST_StructuralFraming") with { IsBrace = true, Volume = 1 }).IfcClass);
        Assert.Contains("NetArea", Single(Element("OST_Floors") with { Area = 40 }).Quantities.Keys);
    }

    [Theory]
    [InlineData("OST_StructuralColumns")]
    [InlineData("OST_Doors")]
    [InlineData("OST_Windows")]
    public void Geometrisi_olmayan_eleman_gonderilmez(string category)
    {
        var reference = Element(category) with { Length = 10 };
        var model = ElementConverter.Convert([reference, reference with { ExportId = Guid.NewGuid(), Volume = 1 }]);
        Assert.Equal((1, 1), (model.Elements.Count, model.Skipped[category]));
    }

    private static LiveElement Single(RevitElementData e) => Assert.Single(ElementConverter.Convert([e]).Elements);

    private static RevitElementData Element(string category) =>
        new() { ExportId = Guid.NewGuid(), ElementId = 42, Category = category, FamilyName = "Basic Wall", TypeName = "P20" };
}
