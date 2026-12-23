using Modules.Takeoff.Ifc;
using System.Text;

namespace Takeoff.UnitTests;

public class IfcReaderTests
{
    [Fact]
    public void IFC4_modelinden_kat_tip_malzeme_beton_sinifi_ve_miktar_okunur()
    {
        var content = IfcReader.Read(Sample.Open("bina_revA.ifc"));

        Assert.Equal("IFC4", content.Schema);
        Assert.Equal(138, content.Elements.Count); // boşluklar (IfcOpeningElement) eleman sayılmaz
        var column = content.Elements.Single(e => e.Name == "S-1-6");
        Assert.Equal(("IfcColumn", "COLUMN", "Kolon 40x40", "1. Kat", 3m, "C30/37", "C30/37"),
            (column.IfcClass, column.PredefinedType, column.TypeName, column.Storey, column.StoreyElevation, column.Materials, column.ConcreteClass));
        Assert.Equal(0.456m, column.Quantities["NetVolume"]);
        Assert.Null(content.Elements.Single(e => e.Name == "D-1-1").ConcreteClass);
    }

    [Fact]
    public void IFC2x3_milimetre_BaseQuantities_ve_tipteki_bilgi_okunur()
    {
        var content = IfcReader.Read(Sample.Open("ornek_ifc2x3.ifc"));

        Assert.Equal("IFC2X3", content.Schema);
        var column = content.Elements.Single(e => e.IfcClass == "IfcColumn");
        Assert.Equal(("Kolon 40x40", "COLUMN", "Betonarme", "C35/45", "Normal Kat", 3m),
            (column.TypeName, column.PredefinedType, column.Materials, column.ConcreteClass, column.Storey, column.StoreyElevation));
        Assert.Equal((3m, 0.48m), (column.Quantities["Length"], column.Quantities["NetVolume"])); // 3000 mm; hacim zaten m³

        var wall = content.Elements.Single(e => e.IfcClass == "IfcWall"); // IfcWallStandardCase
        Assert.Equal(("Gazbeton", "15.225.1105"), (wall.Materials, wall.ClassificationCode));
    }

    [Theory]
    [InlineData("C30/37", "C30/37")]
    [InlineData("Beton - C 25", "C25/30")]
    [InlineData("Yerinde Dökme C35/45 Pompa", "C35/45")]
    [InlineData("Concrete - Cast-in-Place Concrete - 35 MPa", "C35/45")]
    [InlineData("Metal - Steel - 250 MPa", null)]
    [InlineData("Metal - Steel - 45 MPa", null)]
    [InlineData("ABC30", null)]
    [InlineData("C300 profil", null)]
    [InlineData("C99", null)]
    [InlineData(null, null)]
    public void Beton_sinifi_metinden_ayiklanir(string? text, string? expected) => Assert.Equal(expected, IfcReader.ParseConcreteClass(text));

    [Theory]
    [InlineData("bu bir IFC değil")]
    [InlineData("ISO-10303-21;\nHEADER;\nFILE_SCHEMA(('IFC4'));\nENDSEC;\nDATA;\n#1=IFCWALL(")]
    [InlineData("ISO-10303-21;\nHEADER;\nFILE_DESCRIPTION((''),'2;1');\nFILE_NAME('','',(''),(''),'','','');\nFILE_SCHEMA(('IFC4'));\nENDSEC;\nDATA;\nENDSEC;\nEND-ISO-10303-21;")]
    public void Bozuk_veya_bos_dosya_anlasilir_hata_verir(string text) =>
        Assert.Throws<InvalidIfcException>(() => IfcReader.Read(new MemoryStream(Encoding.UTF8.GetBytes(text))));
}
