using SharedKernel;
using System.Text.RegularExpressions;

namespace Modules.Tender.Reading;

/// <summary>Tarif veya mahal listesinde başlığı bulunan poz.</summary>
/// <param name="Unit">"Ölçü:" cümlesinden veya satır sonundan okunan birim; belirtilmemişse null.</param>
internal sealed record Tariff(string Key, string Code, string Name, string? Unit, int Page, string Quote)
{
    /// <summary>
    /// Kurumlar çap veya ölçü çeşitlerini tek tarifte toplar: "204.2100" tarifi 204.2102 ve 204.2103'ü,
    /// "800.101-102" tarifi 800.101 ve 800.102'yi kapsar.
    /// </summary>
    public bool Covers(string itemKey) =>
        itemKey == Key
        || Key.EndsWith("00") && itemKey.Length == Key.Length && itemKey.StartsWith(Key[..^2])
        || Key.Length == itemKey.Length + 3 && (Key[..^3] == itemKey || itemKey[..^3] == Key[..^6] && itemKey[^3..] == Key[^3..]);
}

/// <summary>
/// Birim fiyat tariflerinde poz başlıklarını bulur. Kurumların kendi poz düzenleri olduğundan ("TBF 08.135B", "KKM-ÖBF-25")
/// hangi yazımın poz sayılacağı teklif cetvelindeki önlerden öğrenilir.
/// </summary>
internal static partial class TariffReader
{
    private const int UnitSearchLines = 60;

    public static List<Tariff> Read(DocumentContent document, IReadOnlyList<BidItem> schedule)
    {
        var known = schedule.Where(i => i.PozCode is not null).GroupBy(i => Text.Key(i.PozCode!)).ToDictionary(g => g.Key, g => g.First());
        if (known.Count == 0) return [];
        var prefixes = known.Values.Select(i => LettersBeforeNumber().Match(i.PozCode!).Value.Trim(' ', '-')).Where(p => p.Length > 1)
            .Distinct().OrderByDescending(p => p.Length).Select(p => string.Join(@"\s*", Regex.Split(p, @"[\s\-]+").Select(Regex.Escape)).Replace(@"\s*", @"[\s\-]*")).ToList();
        var pattern = new Regex("^(?:" + string.Join('|', prefixes.Select(p => p + OwnNumber).Append(StandardCode)) + ")");
        var schedulePages = document.Items.Where(i => i.IsBid).Select(i => i.Page).ToHashSet();

        var lines = document.Pages.Where(p => !schedulePages.Contains(p.Number)).SelectMany(p => p.Lines.Select(l => (Page: p.Number, Text: l))).ToList();
        var starts = new List<(int Line, string Key, string Code, string Name)>();
        for (var i = 0; i < lines.Count; i++)
        {
            var text = ListNumber().Replace(lines[i].Text, "");
            if (KnownCode(text, known) is not { } length)
            {
                if (pattern.Match(text) is not { Success: true } match) continue;
                length = match.Length;
            }
            else length += CodeRange().Match(text[length..]).Length;
            starts.Add((i, Text.Key(text[..length]), text[..length].Trim(), text[length..].TrimStart(' ', '-', '–', '—', ':', '.')));
        }

        return starts.Select((s, i) =>
        {
            var end = Math.Min(i + 1 < starts.Count ? starts[i + 1].Line : lines.Count, s.Line + UnitSearchLines);
            // Başlık bir sonraki satıra taşabilir; tarif maddeleri ("1. …") başladığında biter.
            var name = s.Name;
            for (var next = s.Line + 1; next < Math.Min(end, s.Line + 3) && !BodyStart().IsMatch(lines[next].Text); next++) name += " " + lines[next].Text;
            return new Tariff(s.Key, s.Code, name.Trim(), UnitOf(lines[s.Line].Text, lines.GetRange(s.Line, end - s.Line).Select(l => l.Text)), lines[s.Line].Page, lines[s.Line].Text);
        }).ToList();
    }

    /// <summary>
    /// Satır cetveldeki bir pozla başlıyorsa pozun uzunluğu. PDF'te poz ile ad bitişik çıkabilir ("008.1559/İBIZGARA");
    /// o zaman devamındaki kelimenin cetveldeki adda geçmesi gerekir, yoksa "08.135B" yanlışlıkla "08.135" sayılırdı.
    /// </summary>
    private static int? KnownCode(string text, Dictionary<string, BidItem> known)
    {
        int? length = null;
        for (var end = 1; end <= Math.Min(text.Length, PozCode.MaxLength); end++)
        {
            if (!char.IsLetterOrDigit(text[end - 1]) || !known.TryGetValue(Text.Key(text[..end]), out var item)) continue;
            var nextWord = LettersBeforeNumber().Match(text[end..]).Value.Split(' ')[0];
            if (end == text.Length || !char.IsLetterOrDigit(text[end]) || nextWord.Length >= 3 && Text.Key(item.Name).Contains(Text.Key(nextWord)))
                length = end;
        }
        return length;
    }

    private static string? UnitOf(string title, IEnumerable<string> body)
    {
        if (TitleUnit().Match(Text.Normalize(title)) is { Success: true } last) return MeasureUnit.Normalize(Unit(last));
        var measure = body.FirstOrDefault(l => Text.Normalize(l).StartsWith("ölçü"));
        if (measure is null) return null;
        var units = MeasureText().Matches(Text.Normalize(measure)).Select(Unit).Where(MeasureUnit.IsKnown).Select(MeasureUnit.Normalize).Distinct().ToList();
        return units.Count == 1 ? units[0] : null; // birden çok birim geçiyorsa hangisinin geçerli olduğu tahmin edilmez

        static string Unit(Match m) => m.Groups[1].Value.Trim('.', ' ');
    }

    private const string Units = "m²|m³|m2|m3|mt|m|kg|ton|adet|ad|takım|set|metrekare|metreküp|metre";
    private const string StandardCode = @"\d{2}\.\d{3}\.\d{4}(?:/\d+)?(?!\d)";
    private const string OwnNumber = @"[\s\-]*\d[\d.]*(?:\s*-\s*\d{2,3}(?!\d))*(?:/?\p{Lu}{1,3}(?![\p{L}])(?:-\d+)?)?";

    [GeneratedRegex(@"^\s*(?:\d{1,3}\s+)?")]
    private static partial Regex ListNumber();

    [GeneratedRegex(@"^-\d{3}(?!\d)")]
    private static partial Regex CodeRange();

    [GeneratedRegex(@"^[^\d]*")]
    private static partial Regex LettersBeforeNumber();

    [GeneratedRegex(@"^\s*(?:\d+[.)]|ölçü|not\b|-|•)", RegexOptions.IgnoreCase)]
    private static partial Regex BodyStart();

    /// <summary>Satır sonundaki birim ("… Adet", "… [m²]"); "100x100 cm" gibi ölçüler sayılmaz.</summary>
    [GeneratedRegex($@"(?<!\d)\s\[?({Units})\]?$")]
    private static partial Regex TitleUnit();

    [GeneratedRegex($@"(?<![\p{{L}}\d])({Units})(?=[\s.),'])")]
    private static partial Regex MeasureText();
}
