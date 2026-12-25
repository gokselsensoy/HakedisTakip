using System.Text.RegularExpressions;

namespace Addins.Revit;

/// <param name="ElementIds">GlobalId → Revit ElementId; sonuçtan elemanı seçmek için.</param>
/// <param name="Skipped">Gönderilmeyen elemanlar, kategoriye göre sayıları; kullanıcıya gösterilir.</param>
public record ConvertedModel(
    IReadOnlyList<LiveElement> Elements, IReadOnlyDictionary<string, long> ElementIds, IReadOnlyDictionary<string, int> Skipped);

/// <summary>
/// Revit elemanlarını sunucunun beklediği biçime çevirir. Tip adları Revit'in IFC çıktısındaki gibi "Aile:Tip" yazılır;
/// web'de bir tipe öğretilen poz eşlemesi burada da geçerli olur.
/// </summary>
public static partial class ElementConverter
{
    private const double MetresPerFoot = 0.3048;
    private const string DontExport = "DontExport";

    private static readonly Dictionary<string, string> IfcClasses = new()
    {
        ["OST_Walls"] = "IfcWall", ["OST_Floors"] = "IfcSlab", ["OST_Roofs"] = "IfcRoof", ["OST_Ceilings"] = "IfcCovering",
        ["OST_StructuralColumns"] = "IfcColumn", ["OST_Columns"] = "IfcColumn", ["OST_StructuralFraming"] = "IfcBeam",
        ["OST_StructuralFoundation"] = "IfcSlab", ["OST_Doors"] = "IfcDoor", ["OST_Windows"] = "IfcWindow",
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
            if (HasNoGeometry(e) || IfcClassOf(e) is not var (ifcClass, predefinedType) || !ids.TryAdd(globalId, e.ElementId))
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

    /// <summary>Pozun hangi parametreye yazıldığı firmaya göre değişir; ÇŞB düzenindeki ilk değer alınır, "B1010" gibi kodlar atlanır.</summary>
    public static string? PozCodeOf(params string?[] parameters) => parameters.Select(p => p?.Trim()).FirstOrDefault(p => p is not null && PozPattern().IsMatch(p));

    /// <summary>
    /// "Export to IFC" ve "Export to IFC As" parametrelerinin sonucu. Eleman tipten, "Evet/Hayır" (null: tipe göre) sınıftan önce gelir.
    /// </summary>
    public static string? IfcExportAs(bool? exportElement, string? elementAs, bool? exportType, string? typeAs) =>
        (exportElement ?? exportType) == false ? DontExport
        : !string.IsNullOrWhiteSpace(elementAs) ? elementAs : string.IsNullOrWhiteSpace(typeAs) ? null : typeAs;

    /// <summary>
    /// Yalnız çizimde görünen (ör. başka modeldeki kolonun işareti) veya yalnız boşluk açan (kapısız kapı ailesi) elemanlar IFC'ye de
    /// çıkmaz; sayılsaydı adetle ölçülen kapı ve pencere şişerdi.
    /// </summary>
    private static bool HasNoGeometry(RevitElementData e) =>
        e.Category is "OST_StructuralColumns" or "OST_StructuralFraming" or "OST_StructuralFoundation" or "OST_Doors" or "OST_Windows" && e.Volume is null or 0 && e.Materials.Count == 0;

    /// <summary>Kullanıcının IFC dışa aktarımı için yaptığı seçim kategoriden önce gelir. Null: eleman gönderilmez.</summary>
    private static (string Class, string? PredefinedType)? IfcClassOf(RevitElementData e)
    {
        var chosen = e.IfcExportAs?.Trim();
        if (string.Equals(chosen, DontExport, StringComparison.OrdinalIgnoreCase)) return null;
        if (chosen?.StartsWith("Ifc", StringComparison.OrdinalIgnoreCase) == true)
        {
            var parts = chosen.Split('.', 2);
            // "IfcWallType" elemanın değil tipinin sınıfıdır.
            var name = parts[0].EndsWith("Type", StringComparison.Ordinal) ? parts[0][..^4] : parts[0];
            return (name.Replace("StandardCase", null), parts.Length > 1 ? parts[1].ToUpperInvariant() : null);
        }
        // Revit 2027'nin IFC çıktısıyla karşılaştırılarak bulundu: tekil temel, kazık ve radye IfcSlab, duvar altı temel IfcFooting olur.
        if (e.IsWallFoundation) return ("IfcFooting", null);
        if (e.IsCurtainWall) return ("IfcCurtainWall", null);
        if (e.IsBrace) return ("IfcMember", null);
        return IfcClasses.TryGetValue(e.Category, out var ifcClass) ? (ifcClass, null) : null;
    }

    private static Dictionary<string, decimal> Quantities(RevitElementData e, string ifcClass)
    {
        var result = new Dictionary<string, decimal>();
        Add("NetVolume", e.Volume, 3);
        Add("Length", e.Length, 1);
        // Çatıda Revit eğik yüzeyi verir, plan alanı değildir; yanlış miktar yerine boş bırakılır.
        if (ifcClass == "IfcWall") Add("NetSideArea", e.Area, 2);
        // Temelde aynı parametre bütün yüzeylerin toplamıdır.
        else if (ifcClass is "IfcSlab" or "IfcCovering" && e.Category != "OST_StructuralFoundation") Add("NetArea", e.Area, 2);
        return result;

        void Add(string name, double? value, int power)
        {
            if (value is > 0 && Scale(value, power) is { } metric and > 0) result[name] = metric;
        }
    }

    private static decimal? Scale(double? value, int power) =>
        value is { } v && double.IsFinite(v) && Math.Abs(v) < 1e10
            ? Math.Round((decimal)(v * Math.Pow(MetresPerFoot, power)), 6, MidpointRounding.AwayFromZero) : null;

    [GeneratedRegex(@"^\d{2}\.\d{3}\.\d{4}$")]
    private static partial Regex PozPattern();
}
