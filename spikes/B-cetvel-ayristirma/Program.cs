// Spike B: KİK015.5/Y birim fiyat teklif cetvelini PDF'ten satır satır okumak.
// Yöntem 1: Tabula (PdfPig portu) — çizgili tablo (lattice) çıkarımı.
// Kullanım: dotnet run -- <cetvel.pdf>
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Tabula;
using Tabula.Extractors;
using UglyToad.PdfPig;

Console.OutputEncoding = Encoding.UTF8;
var yol = args[0];
using var pdf = PdfDocument.Open(yol, new ParsingOptions { ClipPaths = true });
var tr = CultureInfo.GetCultureInfo("tr-TR");

var satirlar = new List<CetvelSatiri>();
for (var sayfaNo = 1; sayfaNo <= pdf.NumberOfPages; sayfaNo++)
{
    var alan = ObjectExtractor.Extract(pdf, sayfaNo);
    var tablolar = new SpreadsheetExtractionAlgorithm().Extract(alan);
    Console.WriteLine($"Sayfa {sayfaNo}: {tablolar.Count} tablo (lattice)");
    foreach (var tablo in tablolar)
    foreach (var hucreler in tablo.Rows)
    {
        var h = hucreler.Select(c => Temizle(c.GetText())).ToList();
        if (h.Count < 4) continue;
        // Sıra No sütunu tam sayı olan satırlar kalemdir; başlık/dipnot satırları elenir.
        if (!int.TryParse(h[0], out var sira)) continue;
        satirlar.Add(new CetvelSatiri(sayfaNo, sira, h[1], h[2], MiktarOku(h[3]), h[3]));
    }
}

Console.WriteLine($"\nToplam kalem: {satirlar.Count}");
foreach (var s in satirlar)
    Console.WriteLine($"s{s.Sayfa} #{s.SiraNo,-3} | {Kisalt(s.Ad, 55),-55} | {s.Birim,-5} | {(s.Miktar?.ToString("N2", tr) ?? "??? [" + s.MiktarHam + "]"),10}");

var okunamayan = satirlar.Count(s => s.Miktar is null);
Console.WriteLine($"\nMiktarı okunamayan: {okunamayan}");

Console.WriteLine("\n===== Yöntem 2: kelime koordinatları =====");
var k = Koordinat.Oku(yol, Console.WriteLine);
foreach (var s in k)
    Console.WriteLine($"s{s.Sayfa} #{s.SiraNo,-3} | {Kisalt(s.Ad, 60),-60} | {s.Birim,-5} | {(s.Miktar?.ToString("N2", tr) ?? "??? [" + s.MiktarHam + "]"),10}");
Console.WriteLine($"Toplam kalem: {k.Count} · miktarı okunamayan: {k.Count(s => s.Miktar is null)} · birimi boş: {k.Count(s => s.Birim.Length == 0)}");

static string Temizle(string s) => Regex.Replace(s.Replace('\r', ' ').Replace('\n', ' '), @"\s+", " ").Trim();

// Türkçe sayı: binlik nokta, ondalık virgül. Satır kırılmasıyla bölünmüş "102,0 3" → "102,03".
static decimal? MiktarOku(string ham)
{
    var s = Regex.Replace(ham, @"\s+", "");
    if (s.Length == 0) return null;
    return decimal.TryParse(s, NumberStyles.Number, CultureInfo.GetCultureInfo("tr-TR"), out var d) ? d : null;
}

static string Kisalt(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";

record CetvelSatiri(int Sayfa, int SiraNo, string Ad, string Birim, decimal? Miktar, string MiktarHam);
