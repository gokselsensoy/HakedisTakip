using Modules.Takeoff.Calculation;
using Modules.Takeoff.Domain;
using static Takeoff.UnitTests.Sample;

namespace Takeoff.UnitTests;

public class TakeoffCalculatorTests
{
    private static ElementTakeoff One(ModelElement e, params MappingRule[] rules) =>
        new TakeoffCalculator(rules, Measurement, Prices).Calculate([e]).Elements.Single();

    [Fact]
    public void Ornek_binanin_toplamlari_elle_hesapla_ayni()
    {
        var totals = new TakeoffCalculator(Rules, Measurement, Prices).Calculate(RevA.Value).Totals.ToDictionary(t => t.PozCode);

        // Temel 12×1,60×1,60×0,50; kolon 36×0,40×0,40×2,85; kiriş (27×4,60 + 24×4,10)×0,25×0,35; döşeme 3×15,40×9,40×0,15
        const decimal footing = 15.36m, column = 16.416m, slab = 65.142m;
        // Kirişlerin tek tek hacmi 0,4025 ve 0,35875 → 0,403 ve 0,359 (eleman bazında yuvarlanır)
        const decimal beam = 27 * 0.403m + 24 * 0.359m;
        Assert.Equal(footing + column + slab + beam, totals["15.150.1006"].Quantity);

        // Dış duvar: katta 6×4,60 + 4×4,10 = 44 m, yükseklik 2,50; katta iki pencere 1,50×1,20
        Assert.Equal(3 * (44 * 2.5m - 2 * 1.8m), totals["15.220.1012"].Quantity);
        Assert.Equal(Math.Round(totals["15.220.1012"].Quantity * 610, 2), totals["15.220.1012"].Amount);
    }

    [Fact]
    public void Tipe_ozel_esleme_siniflandirmanin_o_da_genel_kuralin_onune_gecer()
    {
        var general = Rule("15.220.1012", QuantityBasis.SideArea, "IfcWall");
        var learned = Rule("15.150.1006", QuantityBasis.Volume, "IfcWall", type: "T");
        var wall = Element("W", "IfcWall", code: "15.225.1105", quantities: [("NetSideArea", 10m), ("NetVolume", 2m)]);

        Assert.Equal((MappingLayer.Rule, "15.220.1012"), Poz(One(Element("W", "IfcWall", quantities: [("NetSideArea", 10m)]), general)));
        Assert.Equal((MappingLayer.Classification, "15.225.1105"), Poz(One(wall, general)));
        Assert.Equal((MappingLayer.Type, "15.150.1006"), Poz(One(wall, general, learned)));

        static (MappingLayer, string) Poz(ElementTakeoff t) => (t.Layer, t.Lines.Single().PozCode);
    }

    [Fact]
    public void Ayni_olcude_en_cok_kosullu_genel_kural_kazanir()
    {
        var line = One(Element("C", quantities: ("NetVolume", 1m)),
            Rule("15.150.1005", QuantityBasis.Volume, "IfcColumn"), Rule("15.150.1006", QuantityBasis.Volume, "IfcColumn", concrete: "C30/37")).Lines.Single();
        Assert.Equal("15.150.1006", line.PozCode);
    }

    [Fact]
    public void Metraja_girmez_isaretlenen_tip_eksik_sayilmaz()
    {
        var excluded = MappingRule.Create(new("IfcFurniture", null, null, null, "T", null, QuantityBasis.Count));
        Assert.Equal(MappingLayer.Excluded, One(Element("M", "IfcFurniture"), excluded).Layer);
        Assert.Equal(MappingLayer.None, One(Element("M", "IfcFurniture")).Layer);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(0.5, 8.4)] // 0,40 m² boşluk eşiğin altında: düşülmez; 1,60 m² düşülür
    [InlineData(2, 10)]
    public void Bosluk_esigi_duvar_alanini_degistirir(double threshold, double expected)
    {
        var wall = Element("W", "IfcWall", Box(0, 0, 0, 4, 0.2, 2.5, null, 0.4m, 1.6m), concrete: null, material: "Tuğla", quantities: ("NetSideArea", 8m));
        var result = new TakeoffCalculator(Rules, Measurement with { WallOpeningThreshold = (decimal)threshold }, Prices).Calculate([wall]);
        Assert.Equal((decimal)expected, result.Totals.Single().Quantity);
    }

    [Fact]
    public void Kalip_temasi_profile_gore_dusulur()
    {
        var column = Element("C", geometry: Box(0, 0, 0, 0.5, 0.5, 3, formwork: 5.5m));
        decimal Area(bool deduct) => new TakeoffCalculator([Rule("15.180.1003", QuantityBasis.FormworkArea)], Measurement with { DeductFormworkContact = deduct }, Prices)
            .Calculate([column]).Totals.Single().Quantity;
        Assert.Equal((5.5m, 6.25m), (Area(true), Area(false))); // temas düşülmezse yanlar 6,00 + alt 0,25
    }

    [Fact]
    public void Donati_orani_hacimden_ton_veya_kg_verir()
    {
        var column = Element("C", quantities: ("NetVolume", 2m));
        var rule = Rule("15.160.1004", QuantityBasis.RebarWeight);
        Assert.Equal((0.28m, "ton"), Of(Prices));
        Assert.Equal((280m, "kg"), Of(new() { ["15.160.1004"] = Price("15.160.1004", "kg", 34) }));

        (decimal, string) Of(Dictionary<string, Modules.Catalog.Contracts.CatalogPrice> prices)
        {
            var line = new TakeoffCalculator([rule], Measurement, prices).Calculate([column]).Elements.Single().Lines.Single();
            return (line.Quantity, line.Unit);
        }
    }

    [Fact]
    public void Birimi_uymayan_poz_metraja_alinmaz_ve_uyari_verir()
    {
        var result = One(Element("C", quantities: ("NetVolume", 2m)), Rule("15.180.1003", QuantityBasis.Volume, "IfcColumn"));
        Assert.Empty(result.Lines);
        Assert.Equal(IssueKind.UnitMismatch, result.Issues.Single().Kind);
    }

    /// <summary>Gerçek bir Revit 2021 dosyasındaki zemin döşemesi: 25 cm beton, altında yalıtım ve blokaj; NetArea bütün yüzeylerin toplamı.</summary>
    [Fact]
    public void Katmanli_dosemenin_hacminde_ve_hatali_net_alanda_uyarir()
    {
        var slab = Element("D", "IfcSlab", material: "Concrete - Rough; Rigid insulation; Rubble", concrete: null, quantities: [("NetVolume", 21.15m), ("GrossArea", 38.46m), ("NetArea", 90.57m)]);

        var volume = One(slab, Rule("15.150.1006", QuantityBasis.Volume, "IfcSlab"));
        Assert.Equal((21.15m, IssueKind.LayeredVolume), (volume.Lines.Single().Quantity, volume.Issues.Single().Kind));

        var concreteOnly = One(slab, Rule("15.150.1006", QuantityBasis.Volume, "IfcSlab", type: "T", factor: 0.4545m));
        Assert.Empty(concreteOnly.Issues);
        Assert.Equal(9.613m, concreteOnly.Lines.Single().Quantity);

        var area = One(slab, Rule("15.220.1012", QuantityBasis.PlanArea, "IfcSlab"));
        Assert.Equal((38.46m, IssueKind.InconsistentQuantity), (area.Lines.Single().Quantity, area.Issues.Single().Kind));
    }

    /// <summary>Aynı Revit dosyasındaki duvar: 12,67 m³ hacim, mm³ sayısıyla ama m³ birimiyle yazılı.</summary>
    [Fact]
    public void Birim_hatasi_olan_hacim_yerine_geometri_kullanilir()
    {
        var wall = Element("D", "IfcWall", geometry: Box(0, 0, 0, 10, 0.2, 3), quantities: [("NetVolume", 6_000_000_000m)]);
        var result = One(wall, Rule("15.150.1006", QuantityBasis.Volume, "IfcWall"));
        Assert.Equal((6m, QuantitySource.Geometry), (result.Lines.Single().Quantity, result.Lines.Single().Source));
        Assert.Equal(IssueKind.InconsistentQuantity, result.Issues.Single().Kind);
    }

    [Fact]
    public void Miktar_yoksa_geometri_o_da_yoksa_uyari()
    {
        var volume = Rule("15.150.1006", QuantityBasis.Volume, "IfcColumn");
        var line = One(Element("C", geometry: Box(0, 0, 0, 0.5, 0.5, 3)), volume).Lines.Single();
        Assert.Equal((0.75m, QuantitySource.Geometry), (line.Quantity, line.Source));
        Assert.Equal(IssueKind.MissingQuantity, One(Element("C"), volume).Issues.Single().Kind);
    }

    [Fact]
    public void Modeldeki_hacim_geometriden_sapinca_ve_yuzey_acikken_uyarir()
    {
        var rule = Rule("15.150.1006", QuantityBasis.Volume, "IfcColumn");
        IEnumerable<IssueKind> Issues(decimal model, ElementGeometry geometry) => One(Element("C", geometry: geometry, quantities: ("NetVolume", model)), rule).Issues.Select(i => i.Kind);
        var box = Box(0, 0, 0, 0.5, 0.5, 4); // 1 m³
        Assert.Empty(Issues(1.019m, box));
        Assert.Equal([IssueKind.Deviation], Issues(1.05m, box));
        Assert.Equal([IssueKind.OpenGeometry], Issues(1.05m, box with { Volume = null, IsClosed = false }));
    }

    [Fact]
    public void Fiyati_olmayan_poz_miktarla_gorunur_tutara_girmez()
    {
        var result = new TakeoffCalculator([Rule("99.999.9999", QuantityBasis.Volume, "IfcColumn")], Measurement, Prices)
            .Calculate([Element("C", quantities: ("NetVolume", 2m))]);
        Assert.Equal((2m, (decimal?)null, 0m), (result.Totals.Single().Quantity, result.Totals.Single().Amount, result.TotalAmount));
        Assert.Equal(IssueKind.MissingPrice, result.Elements.Single().Issues.Single().Kind);
    }
}
