using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Modules.Tender.Reading;

/// <summary>PDF'ten gelen Türkçe metni karşılaştırılabilir hale getirir.</summary>
internal static partial class Text
{
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Küçük harf, tek boşluk, düz tırnak ve tire; görünmeyen karakterler atılır.</summary>
    public static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormKC).ToLower(Turkish))
            result.Append(c switch { '’' or '‘' or '´' or '`' => '\'', '“' or '”' => '"', '–' or '—' or '−' => '-', '\u00ad' or '\u200b' => '\0', _ => c });
        return Whitespace().Replace(result.Replace("\0", "").ToString(), " ").Trim();
    }

    /// <summary>Yalnız harf ve rakam; başlık ve poz numarası karşılaştırması için.</summary>
    public static string Key(string text) => NotAlphanumeric().Replace(Normalize(text), "");

    /// <summary>Kelime kökü yerine ilk harfler: Türkçe ekleri ("yapılması", "yapılmasına") aynı sayar.</summary>
    public static HashSet<string> Tokens(string text, int stem = 6) =>
        NotAlphanumeric().Split(Normalize(text)).Where(t => t.Length > 1 && !Common.Contains(t)).Select(t => t.Length > stem ? t[..stem] : t).ToHashSet();

    /// <summary>İki tanımın benzerliği (0–1): ortak kelimelerin kısa tanıma oranı.</summary>
    public static double Similarity(string a, string b, int stem = 6)
    {
        var (x, y) = (Tokens(a, stem), Tokens(b, stem));
        return x.Count == 0 || y.Count == 0 ? 0 : (double)x.Intersect(y).Count() / Math.Min(x.Count, y.Count);
    }

    private static readonly HashSet<string> Common =
        ["ve", "veya", "ile", "için", "her", "bir", "yerine", "yapılması", "konulması", "montajı", "montaj", "temini", "dahil", "türlü", "çeşit", "uygun", "projesine", "göre"];

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")]
    private static partial Regex NotAlphanumeric();
}
