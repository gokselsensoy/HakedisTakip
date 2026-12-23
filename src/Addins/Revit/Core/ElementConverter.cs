namespace Addins.Revit;

/// <param name="ElementIds">GlobalId → Revit ElementId; sonuçtan elemanı seçmek için.</param>
/// <param name="Skipped">Gönderilmeyen elemanlar, kategoriye göre sayıları; kullanıcıya gösterilir.</param>
public record ConvertedModel(
    IReadOnlyList<LiveElement> Elements, IReadOnlyDictionary<string, long> ElementIds, IReadOnlyDictionary<string, int> Skipped);

/// <summary>
/// Revit elemanlarını sunucunun beklediği biçime çevirir. Tip adları Revit'in IFC çıktısındaki gibi "Aile:Tip" yazılır;
/// web'de bir tipe öğretilen poz eşlemesi burada da geçerli olur.
/// </summary>
public static class ElementConverter
{
    private const double MetresPerFoot = 0.3048;

    private static readonly Dictionary<string, string> IfcClasses = new()
    {
        ["OST_Walls"] = "IfcWall", ["OST_Floors"] = "IfcSlab", ["OST_Roofs"] = "IfcRoof", ["OST_Ceilings"] = "IfcCovering",
        ["OST_StructuralColumns"] = "IfcColumn", ["OST_Columns"] = "IfcColumn", ["OST_StructuralFraming"] = "IfcBeam",
        ["OST_StructuralFoundation"] = "IfcFooting", ["OST_Doors"] = "IfcDoor", ["OST_Windows"] = "IfcWindow",
        ["OST_Stairs"] = "IfcStair", ["OST_Ramps"] = "IfcRamp", ["OST_StairsRailing"] = "IfcRailing"
    };

    /// <summary>Revit'te toplanacak kategoriler.</summary>
    public static IReadOnlyCollection<string> Categories => IfcClasses.Keys;

    public static ConvertedModel Convert(IEnumerable<RevitElementData> elements)
    {
        var (converted, ids, skipped) = (new List<LiveElement>(), new Dictionary<string, long>(), new Dictionary<string, int>());
        foreach (var e in elements)
        {
            var globalId = IfcGuid.From(e.ExportId);
            if (IfcClassOf(e) is not var (ifcClass, predefinedType) || !ids.TryAdd(globalId, e.ElementId))
            {
                skipped[e.Category] = skipped.GetValueOrDefault(e.Category) + 1;
                continue;
            }
            var typeName = $"{e.FamilyName}:{e.TypeName}".Trim(':');
            converted.Add(new(globalId, ifcClass, predefinedType, $"{typeName}:{e.ElementId}", typeName, e.Level, Scale(e.LevelElevation, 1),
                e.Materials, string.IsNullOrWhiteSpace(e.ClassificationCode) ? null : e.ClassificationCode.Trim(), Quantities(e, ifcClass)));
        }
        return new(converted, ids, skipped);
    }

    /// <summary>Kullanıcının IFC dışa aktarımı için yaptığı seçim kategoriden önce gelir. Null: eleman gönderilmez.</summary>
    private static (string Class, string? PredefinedType)? IfcClassOf(RevitElementData e)
    {
        var chosen = e.IfcExportAs?.Trim();
        if (string.Equals(chosen, "DontExport", StringComparison.OrdinalIgnoreCase)) return null;
        if (chosen?.StartsWith("Ifc", StringComparison.OrdinalIgnoreCase) == true)
        {
            var parts = chosen.Split('.', 2);
            // "IfcWallType" elemanın değil tipinin sınıfıdır.
            var name = parts[0].EndsWith("Type", StringComparison.Ordinal) ? parts[0][..^4] : parts[0];
            return (name.Replace("StandardCase", null), parts.Length > 1 ? parts[1].ToUpperInvariant() : null);
        }
        return IfcClasses.TryGetValue(e.Category, out var ifcClass) ? (ifcClass, null) : null;
    }

    private static Dictionary<string, decimal> Quantities(RevitElementData e, string ifcClass)
    {
        var result = new Dictionary<string, decimal>();
        Add("NetVolume", e.Volume, 3);
        Add("Length", e.Length, 1);
        // Çatıda Revit eğik yüzeyi verir, plan alanı değildir; yanlış miktar yerine boş bırakılır.
        if (ifcClass == "IfcWall") Add("NetSideArea", e.Area, 2);
        else if (ifcClass is "IfcSlab" or "IfcCovering") Add("NetArea", e.Area, 2);
        return result;

        void Add(string name, double? value, int power)
        {
            if (value is > 0 && Scale(value, power) is { } metric and > 0) result[name] = metric;
        }
    }

    private static decimal? Scale(double? value, int power) =>
        value is { } v && double.IsFinite(v) && Math.Abs(v) < 1e10
            ? Math.Round((decimal)(v * Math.Pow(MetresPerFoot, power)), 6, MidpointRounding.AwayFromZero) : null;
}
