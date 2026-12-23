using Modules.Catalog.Contracts;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Ifc;
using Modules.Takeoff.Processing;
using System.Text.Json;

namespace Takeoff.UnitTests;

/// <summary>datasets/ifc altındaki örnek bina. Geometri, aec-worker'ın kaydedilmiş çıktısından gelir (güncelliğini Python testi denetler).</summary>
internal static class Sample
{
    public static readonly Lazy<List<ModelElement>> RevA = new(() => Load("A"));
    public static readonly Lazy<List<ModelElement>> RevB = new(() => Load("B"));

    public static Stream Open(string file) => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "ifc", file));

    private static List<ModelElement> Load(string rev)
    {
        var elements = IfcReader.Read(Open($"bina_rev{rev}.ifc")).Elements;
        using var json = Open($"bina_rev{rev}.analysis.json");
        var geometry = JsonSerializer.Deserialize<WorkerAnalysis>(json, JsonSerializerOptions.Web)!.Elements.ToDictionary(e => e.GlobalId);
        foreach (var element in elements) element.Attach(Guid.Empty, geometry[element.GlobalId].ToGeometry());
        return elements;
    }

    public static readonly Dictionary<string, CatalogPrice> Prices = new[]
    {
        Price("15.150.1006", "m³", 3200), Price("15.180.1003", "m²", 560), Price("15.160.1004", "ton", 33800),
        Price("15.220.1012", "m²", 610), Price("15.225.1105", "m²", 790)
    }.ToDictionary(p => p.PozCode);

    public static CatalogPrice Price(string code, string unit, decimal price) => new(code, code, unit, price, "Liste", new(2026, 1, 1));

    public static readonly MeasurementRules Measurement = new("Test", null, false, 0, true, 2, new(80, 140, 130, 90, 100, 100));

    public static MappingRule Rule(string poz, QuantityBasis basis, string? ifcClass = null, string? material = null, string? concrete = null, string? type = null, decimal factor = 1) =>
        MappingRule.Create(new(ifcClass, null, material, concrete, type, poz, basis, factor));

    public static readonly MappingRule[] Rules =
    [
        Rule("15.150.1006", QuantityBasis.Volume, concrete: "C30/37"), Rule("15.180.1003", QuantityBasis.FormworkArea),
        Rule("15.160.1004", QuantityBasis.RebarWeight), Rule("15.220.1012", QuantityBasis.SideArea, "IfcWall", "tuğla")
    ];

    public static ElementGeometry Box(double x, double y, double z, double dx, double dy, double dz, decimal? formwork = null, params decimal[] openings) => new(
        (decimal)(dx * dy * dz), (decimal)(2 * (dx * dy + dy * dz + dx * dz)), (decimal)(Math.Max(dx, dy) * dz), (decimal)(dx * dy), (decimal)(dx * dy),
        formwork, openings, [x, y, z], [x + dx, y + dy, z + dz], true);

    public static ModelElement Element(string id, string ifcClass = "IfcColumn", ElementGeometry? geometry = null, string type = "T", string? material = "C30/37",
        string? concrete = "C30/37", string? code = null, params (string, decimal)[] quantities)
    {
        var element = new ModelElement
        {
            GlobalId = id, IfcClass = ifcClass, Name = id, TypeName = type, Storey = "Kat", Materials = material, ConcreteClass = concrete,
            ClassificationCode = code, Quantities = quantities.ToDictionary(q => q.Item1, q => q.Item2)
        };
        element.Attach(Guid.Empty, geometry);
        return element;
    }
}
