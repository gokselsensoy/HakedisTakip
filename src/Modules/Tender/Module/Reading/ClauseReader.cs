using System.Text;
using System.Text.RegularExpressions;

namespace Modules.Tender.Reading;

public enum DocumentPart { Specification, Contract, Other }

/// <summary>Bir şartname veya sözleşme maddesi ("25.2").</summary>
/// <param name="Heading">Ana maddenin başlığı ("Gecikme halinde uygulanacak cezalar…").</param>
internal sealed record Clause(DocumentPart Part, string Number, string Heading, IReadOnlyList<Sentence> Sentences);

internal sealed record Sentence(int Page, string Text)
{
    public string Normalized { get; } = Reading.Text.Normalize(Text);
}

/// <summary>
/// Sayfa satırlarını "Madde N - başlık" ve "N.M." düzenine göre maddelere ayırır. Tek PDF'te art arda birkaç belge olabilir;
/// numaralama yeniden 1'den başladığında yeni belge başlamış sayılır ve türü ilk maddenin başlığından anlaşılır.
/// </summary>
internal static partial class ClauseReader
{
    /// <summary>Bir alt madde bundan uzun olamaz; son maddeden sonra gelen tarifler ve listeler maddeye karışmasın.</summary>
    private const int MaxClausePages = 3;

    public static List<Clause> Read(IReadOnlyList<PageText> pages)
    {
        var clauses = new List<Clause>();
        var lines = new List<(int Page, string Text)>();
        var (part, article, number, heading) = (DocumentPart.Other, 0, "", "");

        foreach (var page in pages)
        foreach (var line in page.Lines)
        {
            if (PageNumber().IsMatch(line)) continue;
            if (Article().Match(line) is { Success: true } a && int.Parse(a.Groups[1].Value) is var next && (next == 1 || next > article))
            {
                Flush();
                heading = a.Groups[2].Value.Trim();
                if (next == 1) part = PartOf(heading);
                (article, number) = (next, next.ToString());
                continue;
            }
            if (SubclauseNumber(line, article) is { } sub)
            {
                Flush();
                number = sub.Number;
                if (article == 0) heading = "";
                lines.Add((page.Number, sub.Remainder));
                continue;
            }
            lines.Add((page.Number, line));
        }
        Flush();
        return clauses;

        void Flush()
        {
            if (lines.Count > 0 && (number.Length > 0 || article == 0))
            {
                if (article > 0) lines.RemoveAll(l => l.Page >= lines[0].Page + MaxClausePages);
                clauses.Add(new(part, number, heading, Sentences(lines)));
            }
            lines.Clear();
        }
    }

    private static DocumentPart PartOf(string heading)
    {
        var text = Text.Normalize(heading);
        return text.Contains("sözleşmenin taraf") ? DocumentPart.Contract
            : text.Contains("idare") || text.Contains("iş sahibi") ? DocumentPart.Specification : DocumentPart.Other;
    }

    /// <summary>"25.2." veya PDF'in böldüğü "1 8.1." yazımı. Madde içindeyken yalnız o maddenin alt numaraları kabul edilir.</summary>
    private static (string Number, string Remainder)? SubclauseNumber(string line, int article)
    {
        var match = Subclause().Match(line);
        if (!match.Success) return null;
        var number = match.Groups[1].Value.Replace(" ", "").Trim('.');
        return article == 0 || number.StartsWith($"{article}.") ? (number, line[match.Length..].Trim()) : null;
    }

    private static List<Sentence> Sentences(List<(int Page, string Text)> lines)
    {
        var sentences = new List<Sentence>();
        var text = new StringBuilder();
        var page = lines[0].Page;
        foreach (var line in lines)
        {
            var parts = SentenceEnd().Split(line.Text);
            for (var i = 0; i < parts.Length; i++)
            {
                if (text.Length == 0) page = line.Page; else text.Append(' ');
                text.Append(parts[i]);
                if (i < parts.Length - 1 || EndsSentence().IsMatch(line.Text)) Flush();
            }
        }
        Flush();
        return sentences;

        void Flush()
        {
            if (text.Length > 0) sentences.Add(new(page, text.ToString().Trim()));
            text.Clear();
        }
    }

    [GeneratedRegex(@"^\s*\d{0,3}\s*$")]
    private static partial Regex PageNumber();

    [GeneratedRegex(@"^\s*(?:Madde|MADDE)\s+(\d{1,3})\s*[-–.:]+\s*(\p{Lu}?\D.{2,200})$")]
    private static partial Regex Article();

    [GeneratedRegex(@"^\s*(\d(?:\s?\d)?(?:\s?\.\s?\d{1,2}){1,4})(?![\d,])\s*[.\-–)]*\s*(?=\p{L}|\(|\.{3}|$)")]
    private static partial Regex Subclause();

    [GeneratedRegex(@"(?<=[\p{Ll}\d)][.;:])\s+(?=\p{Lu})")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"[.;:]\s*$")]
    private static partial Regex EndsSentence();
}
