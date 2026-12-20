// Yöntem 2: PdfPig kelime koordinatları.
//  1) Başlık kelimeleri ("İş", "Birimi", "Miktarı", "Teklif") → sütun sınırları. Başlıksız devam sayfası öncekini kullanır.
//  2) Sıra No sütununda, beklenen sıradaki (önceki + 1, ya da yeni KISIM'da 1) tam sayı yeni kalemi başlatır.
//  3) Kelimeler satırlara (y toleransı) kümelenir, satır içinde soldan sağa dizilir; çok satırlı hücreler birleştirilir.
//  4) "TOPLAM" satırının altı (dipnotlar) gövdeden çıkarılır.
//  5) Birim/Miktar sütunu içeriğe göre ayırt edilir (sayı → miktar), çünkü başlık hizası güvenilir değil.
using System.Globalization;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

static class Koordinat
{
    public record Satir(int Sayfa, int SiraNo, string Ad, string Birim, string MiktarHam, decimal? Miktar);
    record Sutunlar(double SiraSag, double AdSag, double SayiSag);

    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static List<Satir> Oku(string yol, Action<string> log)
    {
        using var pdf = PdfDocument.Open(yol);
        var sonuc = new List<Satir>();
        Sutunlar? sutun = null;
        var beklenen = 1;
        foreach (var sayfa in pdf.GetPages())
        {
            var kelimeler = sayfa.GetWords().ToList();
            double X(Word w) => w.BoundingBox.Centroid.X;
            var isW = kelimeler.FirstOrDefault(w => w.Text == "İş"); var b = Bul(kelimeler, "Birimi");
            var m = Bul(kelimeler, "Miktarı"); var t = Bul(kelimeler, "Teklif");
            double govdeUst = sayfa.Height;
            if (isW is not null && b is not null && m is not null)
            {
                var sayiSol = Math.Min(b.BoundingBox.Left, m.BoundingBox.Left);
                // Sıra sütununun sağ kenarı "Sıra"/"No" başlığından alınır (ad sütunu başlığı ortalı olduğundan "İş" kelimesi güvenilmez).
                var siraBaslik = kelimeler.Where(w => (w.Text == "Sıra" || w.Text == "No") && w.BoundingBox.Right < isW.BoundingBox.Left).Select(w => w.BoundingBox.Right).DefaultIfEmpty(isW.BoundingBox.Left - 2).Max();
                sutun = new Sutunlar(siraBaslik + 4, sayiSol - 8, t?.BoundingBox.Left - 4 ?? double.MaxValue);
                govdeUst = Math.Min(b.BoundingBox.Bottom, m.BoundingBox.Bottom) - 1;
                if (t is not null) govdeUst = Math.Min(govdeUst, t.BoundingBox.Bottom - 1);
                log($"Sayfa {sayfa.Number}: başlık bulundu");
            }
            else if (sutun is null) { log($"Sayfa {sayfa.Number}: başlık yok, atlandı"); continue; }
            else log($"Sayfa {sayfa.Number}: başlık yok, önceki sayfanın sütunları kullanıldı");

            if (kelimeler.Any(w => w.Text.StartsWith("KISIM", StringComparison.Ordinal) && w.BoundingBox.Top > govdeUst - 200)) beklenen = 1;

            var toplam = kelimeler.FirstOrDefault(w => w.Text.StartsWith("TOPLAM", StringComparison.Ordinal));
            // Gövdenin altı: TOPLAM satırı; yoksa ilk dipnot ("*Tabloya…", "1 Bu sütun…") satırı.
            var dipnot = kelimeler.Where(w => w.Text.StartsWith('*') || w.Text == "Bu").Select(w => w.BoundingBox.Top).DefaultIfEmpty(0).Max();
            var govdeAlt = toplam is not null ? toplam.BoundingBox.Top + 1 : dipnot + 1;
            var govde = kelimeler.Where(w => w.BoundingBox.Top < govdeUst && w.BoundingBox.Bottom > govdeAlt).ToList();

            // Sıra numarası adayları: sıra sütununda tam sayı. Beklenen sırayla doğrulanır.
            var adaylar = govde.Where(w => w.BoundingBox.Right <= sutun.SiraSag + 1 && int.TryParse(w.Text, out _))
                               .OrderByDescending(w => w.BoundingBox.Top).ToList();
            var siralar = new List<Word>();
            foreach (var a in adaylar)
            {
                var n = int.Parse(a.Text);
                if (n == beklenen) { siralar.Add(a); beklenen++; }
                else if (n == 1 && siralar.Count == 0) { siralar.Add(a); beklenen = 2; }
            }

            for (var i = 0; i < siralar.Count; i++)
            {
                // Satır bandı kelime merkezine göre: sıra numarasının yarım satır üstünden, bir sonraki sıra numarasının yarım satır üstüne kadar.
                var yarim = siralar[i].BoundingBox.Height;
                var ust = siralar[i].BoundingBox.Centroid.Y + yarim;
                var alt = i + 1 < siralar.Count ? siralar[i + 1].BoundingBox.Centroid.Y + yarim : govdeAlt;
                var hucre = govde.Where(w => w != siralar[i] && w.BoundingBox.Centroid.Y <= ust && w.BoundingBox.Centroid.Y > alt).ToList();
                var ad = Metin(hucre.Where(w => X(w) > sutun.SiraSag && X(w) < sutun.AdSag));
                var sayiSutunu = hucre.Where(w => X(w) >= sutun.AdSag && X(w) < sutun.SayiSag).ToList();
                // Sayısal parçalar miktar, diğerleri birim. "102,0" + "3" gibi kırılmalar birleştirilir.
                var miktarParca = sayiSutunu.Where(w => Regex.IsMatch(w.Text, @"^[\d.,%]+$")).OrderByDescending(w => Math.Round(w.BoundingBox.Top)).ThenBy(w => w.BoundingBox.Left);
                var birimParca = sayiSutunu.Where(w => !Regex.IsMatch(w.Text, @"^[\d.,%]+$"));
                var miktarHam = string.Concat(miktarParca.Select(w => w.Text));
                decimal? miktar = decimal.TryParse(miktarHam, NumberStyles.Number, Tr, out var d) ? d : null;
                sonuc.Add(new Satir(sayfa.Number, int.Parse(siralar[i].Text), ad, Metin(birimParca), miktarHam, miktar));
            }
        }
        return sonuc;
    }

    // Kelimeleri satırlara kümeler (y farkı < yarım yazı yüksekliği), satırları yukarıdan aşağı, kelimeleri soldan sağa dizer.
    static string Metin(IEnumerable<Word> kelimeler)
    {
        var satirlar = new List<List<Word>>();
        foreach (var w in kelimeler.OrderByDescending(w => w.BoundingBox.Centroid.Y))
        {
            var s = satirlar.LastOrDefault();
            if (s is not null && Math.Abs(s[0].BoundingBox.Centroid.Y - w.BoundingBox.Centroid.Y) < Math.Max(2.5, w.BoundingBox.Height / 2)) s.Add(w);
            else satirlar.Add([w]);
        }
        return string.Join(" ", satirlar.Select(s => string.Join(" ", s.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text))));
    }

    static Word? Bul(List<Word> k, string metin) => k.FirstOrDefault(w => w.Text.StartsWith(metin, StringComparison.Ordinal));
}
