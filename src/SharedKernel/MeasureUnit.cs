namespace SharedKernel;

/// <summary>Ölçü birimi yazımlarını tek biçime indirger ("M3", "metreküp" → "m³"). Tanınmayan birim olduğu gibi kalır.</summary>
public static class MeasureUnit
{
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["m"] = "m", ["mt"] = "m", ["mt."] = "m", ["mtül"] = "m", ["metretül"] = "m", ["metre"] = "m",
        ["m2"] = "m²", ["m^2"] = "m²", ["m²"] = "m²", ["metrekare"] = "m²",
        ["m3"] = "m³", ["m^3"] = "m³", ["m³"] = "m³", ["metreküp"] = "m³",
        ["kg"] = "kg", ["kilogram"] = "kg",
        ["ton"] = "ton", ["tn"] = "ton", ["t"] = "ton",
        ["ad"] = "adet", ["ad."] = "adet", ["adt"] = "adet", ["adet"] = "adet",
        ["tk"] = "takım", ["set"] = "takım", ["takım"] = "takım",
        ["sa"] = "saat", ["saat"] = "saat", ["cm"] = "cm", ["ay"] = "ay", ["gün"] = "gün", ["lt"] = "lt", ["litre"] = "lt",
    };

    public static bool IsKnown(string? text) => Aliases.ContainsKey((text ?? string.Empty).Trim());

    public static string Normalize(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        return Aliases.GetValueOrDefault(trimmed, trimmed);
    }
}
