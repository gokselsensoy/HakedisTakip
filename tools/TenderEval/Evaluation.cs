using Modules.Catalog.Contracts;
using Modules.Tender.Checks;
using Modules.Tender.Reading;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace TenderEval;

/// <summary>
/// Okuyucuyu, kurumların kendi sitelerinde yayımladığı gerçek belgelerle ölçer. Belgeler depoda yoktur; etiketler.json'da yalnız
/// adresleri, SHA-256 özetleri ve elle kontrol edilmiş beklenen değerler durur.
/// </summary>
internal static class Evaluation
{
    /// <param name="Tuned">Kurallar bu belgeye bakılarak geliştirildi; sonucu bağımsız bir ölçüm değildir.</param>
    /// <param name="Items">Cetveldeki satır sayısı.</param>
    /// <param name="Fields">Belgede gerçekten bulunan bilgiler. "" boş bırakılmış, "*" değer uzun metin.</param>
    private record Label(string Name, string Url, string Sha256, bool Tuned, int Items, Dictionary<string, string>? Fields);

    private record Score(string Name, bool Tuned, int Items, int ExpectedItems, int Correct, int Wrong, int Missed, int Extra, List<string> Notes, double Seconds);

    public static void Run(string labelFile, string directory)
    {
        var labels = JsonSerializer.Deserialize<List<Label>>(File.ReadAllText(labelFile), JsonSerializerOptions.Web)!;
        var files = Directory.EnumerateFiles(directory, "*.pdf", SearchOption.AllDirectories)
            .GroupBy(f => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f)))).ToDictionary(g => g.Key, g => g.First());
        foreach (var missing in labels.Where(l => !files.ContainsKey(l.Sha256))) Console.WriteLine($"Dosya yok, ölçülmedi: {missing.Name} — {missing.Url}");

        var scores = labels.Where(l => files.ContainsKey(l.Sha256)).AsParallel().AsOrdered().Select(l => Measure(l, files[l.Sha256])).ToList();
        Console.WriteLine("| Belge | Geliştirmede görüldü | Cetvel satırı | Şartname bilgisi: doğru / yanlış / kaçan / fazla | Süre |");
        Console.WriteLine("|---|---|---|---|---|");
        foreach (var s in scores)
            Console.WriteLine($"| {s.Name} | {(s.Tuned ? "evet" : "hayır")} | {s.Items} / {s.ExpectedItems} | {(s.Correct + s.Wrong + s.Missed + s.Extra == 0 ? "—" : $"{s.Correct} / {s.Wrong} / {s.Missed} / {s.Extra}")} | {s.Seconds:0.0} sn |");
        Console.WriteLine($"\nToplam şartname bilgisi: {scores.Sum(s => s.Correct)} doğru, {scores.Sum(s => s.Wrong)} yanlış, {scores.Sum(s => s.Missed)} kaçan, {scores.Sum(s => s.Extra)} fazla.");
        foreach (var note in scores.SelectMany(s => s.Notes.Select(n => $"{s.Name}: {n}"))) Console.WriteLine($"- {note}");
    }

    private static Score Measure(Label label, string file)
    {
        var watch = Stopwatch.StartNew();
        using var stream = File.OpenRead(file);
        var content = PdfReader.Read(stream);
        var report = TenderChecker.Check([new(Guid.Empty, label.Name, false, content)], new Dictionary<string, CatalogPrice>(), []);
        var seconds = watch.Elapsed.TotalSeconds;

        var (correct, wrong, missed, extra) = (0, 0, 0, 0);
        var notes = new List<string>();
        if (label.Fields is { } expected)
        {
            var found = report.Fields.Where(f => f.Field.Status != FieldStatus.NotFound).ToLookup(f => f.Field.Key, f => f.Field.Value ?? "");
            foreach (var (key, value) in expected)
                if (!found.Contains(key)) { missed++; notes.Add($"{key} kaçtı ({value})"); }
                else if (value == "*" ? found[key].Any(v => v.Length > 0) : found[key].All(v => v == value)) correct++;
                else { wrong++; notes.Add($"{key} yanlış: {string.Join(" / ", found[key])}, doğrusu {value}"); }
            foreach (var group in found.Where(g => !expected.ContainsKey(g.Key))) { extra++; notes.Add($"{group.Key} belgede yok, {string.Join(" / ", group)} bulundu"); }
        }
        return new(label.Name, label.Tuned, report.Items.Count, label.Items, correct, wrong, missed, extra, notes, seconds);
    }
}
