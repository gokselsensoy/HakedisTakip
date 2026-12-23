using System.Text.RegularExpressions;

namespace Modules.Tender.Reading;

public enum FieldStatus { Found, Blank, NotFound }

/// <summary>Şartnameden çıkarılan bir bilgi.</summary>
/// <param name="Value">Karşılaştırılabilir kısa değer ("% 3", "30 gün", "Yok").</param>
/// <param name="Quote">Belgede aynen geçen cümle. Değer hiçbir zaman alıntısız gösterilmez.</param>
public record TenderField(
    string Key, string Label, DocumentPart Part, FieldStatus Status, string? Value, string? Clause, int? Page, string? Quote);

/// <summary>
/// İdari alanları kurallarla çıkarır. Çapa madde başlığıdır; madde numarası belgeden belgeye kaydığı için kullanılmaz.
/// Bulunamayan alan "bulunamadı" olarak döner, tahmin edilmez.
/// </summary>
internal static partial class FieldReader
{
    /// <param name="Value">Eşleşmeden değeri üretir; null dönerse sonraki cümleye bakılır.</param>
    private sealed record Rule(string Pattern, Func<Match, string?> Value)
    {
        public Regex Regex { get; } = new(Pattern, RegexOptions.CultureInvariant);
    }

    /// <param name="Heading">Aranacak maddelerin başlığı; null ise bütün maddeler.</param>
    private sealed record Definition(string Key, string Label, string? Heading, params Rule[] Rules)
    {
        public Regex? HeadingRegex { get; } = Heading is null ? null : new(Heading, RegexOptions.CultureInvariant);
        /// <summary>Madde başlığı olmayan ilanlarda da aranabilir: kalıp tek başına yeterince ayırt edicidir.</summary>
        public bool InNotices { get; init; }
        /// <summary>Kalıp yalnız bir başlık cümlesini bulur ("… işler:"); değer ondan sonra gelen metindir.</summary>
        public bool ValueFollows { get; init; }
        /// <summary>Bir önceki cümleyle birlikte okunur (süreleri iki cümleye bölünmüş maddeler).</summary>
        public bool WithPrevious { get; init; }
    }

    private const string Percent = @"(?:%|yüzde)\s*(\d+(?:,\d+)?)";
    private const string Days = @"(?:(\d+)\s*(?:-\s*\p{L}+\s*)?(?:\([^)]*\)\s*)?|[\p{L} ]+\((\d+)\)\s*)(?:takvim\s+)?(gün|ay)\p{L}*";

    private static Rule Is(string pattern, string value) => new(pattern, _ => value);
    private static Rule Rate(string pattern) => new(pattern, m => $"% {m.Groups[1].Value}");
    private static Rule DayCount(string pattern) => new(pattern, m => $"{(m.Groups[1].Success ? m.Groups[1] : m.Groups[2]).Value} {m.Groups[3].Value}");

    private static readonly Definition[] Definitions =
    [
        new("bid-type", "Teklif ve sözleşme türü", @"teklif ve sözleşme türü|sözleşmenin türü",
            Is(@"birim fiyat.*götürü|götürü.*birim fiyat|karma sözleşme", "Karma"),
            Is(@"götürü bedel", "Anahtar teslimi götürü bedel"), Is(@"birim fiyat", "Birim fiyat")),
        new("bid-type", "Teklif ve sözleşme türü", @"^$",
            Is(@"götürü bedel sözleşme", "Anahtar teslimi götürü bedel"), Is(@"birim fiyat sözleşme", "Birim fiyat")) { InNotices = true },
        new("partial-bid", "Kısmi teklif", @"kısmi teklif",
            Is(@"işin tamamı için teklif|kısmi teklif verilemez|kısmi teklif verilmeyecek", "Verilemez"), Is(@"kısmi teklif verilebilir|kısımlar için teklif", "Verilebilir")),
        new("partial-bid", "Kısmi teklif", @"^$", Is(@"ihalede,? işin tamamı için teklif", "Verilemez"), Is(@"kısmi teklif verilebilir", "Verilebilir")) { InNotices = true },
        new("bid-validity", "Teklif geçerlilik süresi", @"geçerlilik süresi", DayCount($@"itibaren\s+(?:en az\s+)?{Days}")),
        new("bid-validity", "Teklif geçerlilik süresi", @"^$", DayCount($@"tekliflerin geçerlilik süresi.*itibaren\s+(?:en az\s+)?{Days}")) { InNotices = true },
        new("bid-bond", "Geçici teminat", @"^geçici teminat$", Rate(Percent)),
        new("bid-bond", "Geçici teminat", @"^$", Rate($@"{Percent}.*geçici teminat ver")) { InNotices = true },
        new("abnormally-low", "Sınır değerin altındaki teklif", @"sınır değer|aşırı düşük",
            Is(@"açıklama isten(?:il)?meksizin (?:redded|değerlendirme dışı)", "Açıklama istenmeden reddedilir"),
            Is(@"altında kalan.*değerlendirme dışı", "Değerlendirme dışı bırakılır"),
            Is(@"açıklama (?:iste|talep)|ayrıntılar\p{L}* yazılı olarak iste", "Açıklama istenir")),
        new("abnormally-low", "Sınır değerin altındaki teklif", @"^$",
            Is(@"sınır değer.*açıklama isten(?:il)?meksizin", "Açıklama istenmeden reddedilir"), Is(@"sınır değer.*açıklama (?:iste|talep)", "Açıklama istenir")) { InNotices = true },
        new("threshold-n", "Sınır değer katsayısı (N)", null, new Rule(@"\(?\bn\b\)?\s*[=:]\s*(\d(?:[.,]\d+)?)", m => m.Groups[1].Value.Replace('.', ','))) { InNotices = true },
        new("performance-bond", "Kesin teminat", @"^kesin teminat$|teminata ilişkin hükümler",
            Rate($@"(?:ihale|sözleşme) bedel.*?{Percent}")),
        new("price-adjustment", "Fiyat farkı", @"fiyat farkı|uygulanmasına ilişkin",
            Is(@"fiyat farkı (?:hesaplan|öden|veril|uygulan)m[ae]y[ae]c[ae]k", "Yok"), Is(@"fiyat farkı (?:hesaplanacak|ödenecek|verilecek|uygulanacak)", "Var")),
        new("advance", "Avans", @"avans|uygulanmasına ilişkin",
            Is(@"avans (?:\p{L}+ )?(?:veril|öden|yapıl)m[ae]y[ae]c[ae]k", "Yok"),
            new(@$"{Percent}(?=.*avans verilecek)", m => $"Var, % {m.Groups[1].Value}"),
            Is(@"avans\b.*(?:verilecektir|ödenecektir)", "Var")),
        new("duration", "İşin süresi", @"başlama ve bitirme|(?:işin|sözleşmenin) süresi",
            DayCount($@"{Days}\s+içinde\s+(?:\([^)]*\)\s*)?(?:\p{{L}}+\s+)?(?:tamamla|bitir)"), DayCount($@"itibaren\s+{Days}")),
        new("duration", "İşin süresi", @"^$", DayCount($@"yer teslim\p{{L}}* (?:tarihinden )?itibaren\s+{Days}")) { InNotices = true },
        new("delay-penalty", "Günlük gecikme cezası", @"gecikme halinde|gecikme ceza|cezalar", Rate(@"%\s*(0,\d+)")),
        new("penalty-cap", "Gecikme cezası üst sınırı", @"gecikme halinde|gecikme ceza|cezalar",
            Rate($@"{Percent}\S*\s*(?:\([^)]*\)\S*\s*)?(?:oranını |ini |ını )?(?:geçemez|aşamaz|aşmayacak)")),
        new("payment", "Hakediş onay ve ödeme süresi", @"ödeme yeri|ödemeler", new Rule(@".*gün içinde.*öde(?:n|me yap).*", m => PaymentDays(m.Value))) { WithPrevious = true },
        new("subcontracting", "Alt yüklenici", @"alt yüklenici(?:ler)?$",
            Is(@"tamamı veya bir kısmı.*yaptırılamaz|alt yüklenici\p{L}* (?:çalıştırılamaz|çalıştırılmayacak)", "Çalıştırılamaz"),
            Is(@"idare\p{L}* (?:\p{L}+ )?onayı ile.*alt yüklenici|alt yüklenici çalıştırılabilir", "İdare onayıyla")),
        new("subcontracting", "Alt yüklenici", @"^$", Is(@"idarenin onayı ile alt yüklenici çalıştırılabilir", "İdare onayıyla"), Is(@"alt yüklenici çalıştırılamaz", "Çalıştırılamaz")) { InNotices = true },
        new("experience", "İş deneyimi", null, Rate($@"teklif edilen bedelin {Percent}.*(?:deneyim|benzer iş)")) { InNotices = true },
        new("similar-work", "Benzer iş", null,
            new Rule(@"benzer iş olarak kabul edilecek işler(?!.*denk).*:$", _ => "")) { InNotices = true, ValueFollows = true },
        new("non-price", "Fiyat dışı unsur", null,
            Is(@"(?:sadece|yalnız\p{L}*) fiyat esas", "Yok, yalnız fiyat"), Is(@"fiyat dışı unsur \(?\p{L}*\)? ?puan", "Var")) { InNotices = true },
        new("warranty", "Teminat süresi", @"^teminat süresi$", Is(@"kesin kabul tarihi arasında", "Kesin kabule kadar"), new Rule(@"(\d+)\s*(?:\([^)]*\)\s*)?(ay|yıl)", m => $"{m.Groups[1].Value} {m.Groups[2].Value}")),
        new("quantity-increase", "Miktar artışında fiyat değişimi sınırı", null, Rate($@"miktarında {Percent}\S*\s*aşan artış"))
    ];

    public static List<TenderField> Read(IReadOnlyList<Clause> clauses)
    {
        var fields = new List<TenderField>();
        foreach (var part in clauses.GroupBy(c => c.Part))
        foreach (var sameKey in Definitions.GroupBy(d => d.Key))
        {
            var candidates = sameKey.Select(d => Find(d, part.Key, part)).OfType<TenderField>().ToList();
            if ((candidates.Find(f => f.Status == FieldStatus.Found) ?? candidates.FirstOrDefault()) is { } field) fields.Add(field);
        }

        // Hiçbir belgede bulunmayan alan da listede görünür: kullanıcı ona kendisi bakmalıdır.
        foreach (var missing in Definitions.Where(d => fields.All(f => f.Key != d.Key)).DistinctBy(d => d.Key).ToList())
            fields.Add(new(missing.Key, missing.Label, DocumentPart.Other, FieldStatus.NotFound, null, null, null, null));

        var order = Definitions.Select(d => d.Key).Distinct().ToList();
        return fields.OrderBy(f => order.IndexOf(f.Key)).ThenBy(f => f.Part).ToList();
    }

    private static TenderField? Find(Definition definition, DocumentPart part, IEnumerable<Clause> clauses)
    {
        if (part == DocumentPart.Other && !definition.InNotices) return null;
        var relevant = clauses.Where(c => definition.HeadingRegex?.IsMatch(Text.Normalize(c.Heading)) != false).ToList();
        foreach (var rule in definition.Rules)
        foreach (var clause in relevant)
        for (var i = 0; i < clause.Sentences.Count; i++)
        {
            var sentence = clause.Sentences[i];
            if (definition.WithPrevious && i > 0 && clause.Sentences[i - 1].Normalized.Contains("gün içinde"))
                sentence = new(clause.Sentences[i - 1].Page, $"{clause.Sentences[i - 1].Text} {sentence.Text}");
            if (rule.Regex.Match(sentence.Normalized) is not { Success: true } match) continue;
            if (definition.ValueFollows) return Following(definition, part, clause, i);
            if (rule.Value(match) is { Length: > 0 } value)
                return new(definition.Key, definition.Label, part, FieldStatus.Found, value, clause.Number, sentence.Page, sentence.Text);
        }

        if (definition.Heading is not null)
            foreach (var clause in relevant)
                if (clause.Sentences.FirstOrDefault(s => s.Normalized.Contains("boş bırakılmıştır")) is { } blank)
                    return new(definition.Key, definition.Label, part, FieldStatus.Blank, null, clause.Number, blank.Page, blank.Text);
        return null;
    }

    private static TenderField Following(Definition definition, DocumentPart part, Clause clause, int title)
    {
        // Doldurulmamış form satırı ("… Tebliğinden seçilecektir):") değer değildir.
        var following = clause.Sentences.Skip(title + 1).TakeWhile(s => !s.Normalized.Contains("boş bırakılmıştır") && !s.Normalized.EndsWith(':')).Take(3).ToList();
        var text = string.Join(' ', following.Select(s => s.Text));
        return text.Length > 0
            ? new(definition.Key, definition.Label, part, FieldStatus.Found, Shorten(text), clause.Number, following[0].Page, text)
            : new(definition.Key, definition.Label, part, FieldStatus.Blank, null, clause.Number, clause.Sentences[title].Page,
                string.Join(' ', clause.Sentences.Skip(title).Take(2).Select(s => s.Text)));
    }

    /// <summary>"en geç otuz gün içinde onaylandıktan sonra otuz gün içinde … on beş gün içinde ödenir" → "30 + 30 + 15 gün".</summary>
    private static string? PaymentDays(string sentence)
    {
        var days = DayPhrase().Matches(sentence).Select(m => NumberOf(m.Groups[1].Value)).ToList();
        return days.Count > 0 && days.All(d => d is not null) ? $"{string.Join(" + ", days)} gün" : null;
    }

    private static readonly Dictionary<string, int> NumberWords = new()
    {
        ["bir"] = 1, ["iki"] = 2, ["üç"] = 3, ["dört"] = 4, ["beş"] = 5, ["altı"] = 6, ["yedi"] = 7, ["sekiz"] = 8, ["dokuz"] = 9,
        ["on"] = 10, ["yirmi"] = 20, ["otuz"] = 30, ["kırk"] = 40, ["elli"] = 50, ["altmış"] = 60, ["yetmiş"] = 70, ["seksen"] = 80, ["doksan"] = 90
    };

    private static int? NumberOf(string text)
    {
        if (int.TryParse(text, out var number)) return number;
        var words = text.Split(' ').Select(w => NumberWords.GetValueOrDefault(w)).Where(n => n > 0).ToList();
        return words.Count == 0 ? null : words.Sum();
    }

    private static string Shorten(string text) => text.Length > 160 ? text[..160].Trim() + "…" : text.Trim(' ', ',', ';', '.');

    [GeneratedRegex(@"((?:\d+|(?:on|yirmi|otuz|kırk|elli|altmış|yetmiş|seksen|doksan)(?: (?:bir|iki|üç|dört|beş|altı|yedi|sekiz|dokuz))?|beş|yedi|üç))\s*(?:\([^)]*\)\s*)?(?:iş |takvim )?gün içinde")]
    private static partial Regex DayPhrase();
}
