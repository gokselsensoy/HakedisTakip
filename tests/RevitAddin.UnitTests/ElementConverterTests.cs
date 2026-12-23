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
        Assert.Empty(Single(Element("OST_StructuralColumns") with { Area = 10 }).Quantities);
    }

    [Fact]
    public void Hesaplanmamis_veya_bozuk_olcu_gonderilmez() =>
        Assert.Empty(Single(Element("OST_Walls") with { Volume = 0, Area = double.NaN, Length = double.PositiveInfinity }).Quantities);

    [Theory]
    [InlineData("IfcSlab.BaseSlab", "IfcSlab", "BASESLAB")]
    [InlineData("IfcWallType", "IfcWall", null)]
    [InlineData("IfcWallStandardCase", "IfcWall", null)]
    [InlineData("", "IfcFooting", null)]
    public void Kullanicinin_ifc_secimi_kategoriden_once_gelir(string chosen, string expected, string? predefined)
    {
        var element = Single(Element("OST_StructuralFoundation") with { IfcExportAs = chosen });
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

    private static LiveElement Single(RevitElementData e) => Assert.Single(ElementConverter.Convert([e]).Elements);

    private static RevitElementData Element(string category) =>
        new() { ExportId = Guid.NewGuid(), ElementId = 42, Category = category, FamilyName = "Basic Wall", TypeName = "P20" };
}
