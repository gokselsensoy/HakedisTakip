using BuildingBlocks.Infrastructure.Files;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;

namespace Modules.Tender.Reading;

public static class PdfReader
{
    public const int MaxPages = 1000;

    public static DocumentContent Read(Stream stream)
    {
        try
        {
            using var document = PdfDocument.Open(stream);
            if (document.NumberOfPages > MaxPages)
                throw TableFile.Invalid("Dosya", $"En fazla {MaxPages} sayfalık PDF yüklenebilir.");
            var schedule = new BidScheduleReader();
            var pages = new List<PageText>();
            foreach (var page in document.GetPages())
            {
                var words = page.GetWords().Where(w => !string.IsNullOrWhiteSpace(w.Text)).ToList();
                pages.Add(new(page.Number, Lines(words)));
                schedule.Read(page, words);
            }
            return new(pages, schedule.Items) { DeclaredTotal = schedule.DeclaredTotal };
        }
        catch (PdfDocumentEncryptedException)
        {
            throw TableFile.Invalid("Dosya", "PDF parola korumalı; parolasını kaldırıp yeniden yükleyin.");
        }
        catch (Exception e) when (e is not FluentValidation.ValidationException and not OutOfMemoryException) // kütüphane bozuk dosyada çok çeşitli hatalar verir
        {
            throw TableFile.Invalid("Dosya", "PDF okunamadı; dosya bozuk olabilir.");
        }
    }

    /// <summary>Kelimeleri satırlara kümeler; satırlar yukarıdan aşağı, kelimeler soldan sağa.</summary>
    internal static List<string> Lines(IEnumerable<Word> words)
    {
        var lines = new List<(double Y, List<Word> Words)>();
        foreach (var word in words.OrderByDescending(w => w.BoundingBox.Bottom))
        {
            var height = Math.Max(word.BoundingBox.Height, 4);
            if (lines.Count > 0 && Math.Abs(lines[^1].Y - word.BoundingBox.Bottom) < height / 2) lines[^1].Words.Add(word);
            else lines.Add((word.BoundingBox.Bottom, [word]));
        }
        return lines.Select(l => string.Join(' ', l.Words.OrderBy(w => w.BoundingBox.Left).Select(w => Clean(w.Text)))).ToList();
    }

    /// <summary>
    /// Kontrol karakterlerini atar (PostgreSQL jsonb NUL kabul etmez) ve eski Türkçe yazı tiplerinin yanlış kodladığı harfleri
    /// düzeltir: "ĠĢin baĢlama" → "İşin başlama". Bu üç harf Türkçede zaten kullanılmaz.
    /// </summary>
    internal static string Clean(string text) => string.Concat(text.Where(c => !char.IsControl(c)).Select(c => c switch { 'Ġ' => 'İ', 'ġ' => 'Ş', 'Ģ' => 'ş', _ => c }));
}
