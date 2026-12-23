using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Domain.Hesaplama
{
    /// <summary>Endeks değeri; yayımlanmamışsa null.</summary>
    public delegate decimal? EndeksOku(string endeksKodu, DateOnly ay);

    /// <param name="PlanAyi">İş programına göre işin yapılması gereken ay.</param>
    /// <param name="EndeksAyi">Pn'i kullanılan ay (plan ayı ile uygulama ayından Pn'i düşük olan).</param>
    /// <param name="IsTutari">Dilimin iş tutarı.</param>
    /// <param name="DusulenAvans">An'dan düşülen avans mahsubu (Pn &lt; 1 ise 0).</param>
    public record FiyatFarkiDilimi(
        DateOnly PlanAyi, DateOnly EndeksAyi, decimal IsTutari, decimal DusulenAvans, decimal Pn, decimal Tutar);

    /// <summary>Eksik endeks varsa <paramref name="Dilimler"/> boştur; tutar uydurulmaz.</summary>
    public record FiyatFarkiSonucu(IReadOnlyList<FiyatFarkiDilimi> Dilimler, IReadOnlyList<string> EksikEndeksler)
    {
        public bool Hesaplandi => EksikEndeksler.Count == 0;
        public decimal Toplam => Dilimler.Sum(d => d.Tutar);
    }

    /// <summary>
    /// 4734 sayılı Kanuna göre ihale edilen yapım işlerinde fiyat farkı (2013/5217, 2025/10132 ile değişik Esaslar).
    ///   F  = An × B × (Pn − 1)                              md. 5/1
    ///   Pn = Σ ağırlık × (güncel endeks / temel endeks)     md. 5/1
    /// Avans mahsubu An'dan düşülür; Pn &lt; 1 ise düşülmez (md. 6/6).
    /// İş programının gerisinde kalan kısımda plan ayı ile uygulama ayından düşük olanı esas alınır (md. 7/2);
    /// program ilerisindeki iş yapıldığı ayla hesaplanır (md. 7/5).
    /// Esaslar'da yuvarlama kuralı yok: Pn altı haneye, tutar kuruşa yuvarlanır (docs/hesap-kurallari.md, kural 8).
    /// </summary>
    public static class FiyatFarkiHesaplayici
    {
        public const int PnHanesi = 6;

        /// <param name="oncekiKumulatif">Önceki hakedişlerin iş tutarı.</param>
        /// <param name="kumulatif">Bu hakediş dahil iş tutarı.</param>
        /// <param name="avansMahsubu">Bu hakedişte mahsup edilen avans.</param>
        /// <param name="endeksAyi">Uygulama ayının yerine kullanılacak endeks ayı (md. 6/2 geçici hesap). Boşsa uygulama ayı.</param>
        public static FiyatFarkiSonucu Hesapla(
            FiyatFarkiAyari ayar,
            IReadOnlyCollection<IsProgramiAyi> isProgrami,
            decimal oncekiKumulatif,
            decimal kumulatif,
            decimal avansMahsubu,
            DateOnly uygulamaAyi,
            EndeksOku endeks,
            DateOnly? endeksAyi = null)
        {
            uygulamaAyi = AyBasi(uygulamaAyi);
            var fiiliAy = endeksAyi is { } e ? AyBasi(e) : uygulamaAyi;
            var eksik = new SortedSet<string>(StringComparer.Ordinal);
            var isTutari = kumulatif - oncekiKumulatif;
            var fiiliPn = PnHesapla(ayar, fiiliAy, endeks, eksik);

            var dilimler = Dilimle(isProgrami, oncekiKumulatif, kumulatif, uygulamaAyi)
                .Select(d =>
                {
                    var planPn = d.Ay == uygulamaAyi ? fiiliPn : PnHesapla(ayar, d.Ay, endeks, eksik);
                    return planPn < fiiliPn ? (d.Ay, EndeksAyi: d.Ay, d.Tutar, Pn: planPn) : (d.Ay, EndeksAyi: fiiliAy, d.Tutar, Pn: fiiliPn);
                })
                .ToList();
            if (eksik.Count > 0) return new([], [.. eksik]);

            var sonuc = new List<FiyatFarkiDilimi>();
            var kalanAvans = avansMahsubu;
            for (var i = 0; i < dilimler.Count; i++)
            {
                var (planAyi, kullanilanAy, tutar, pn) = dilimler[i];
                // Avans dilimlere iş tutarıyla orantılı bölünür; kuruş farkı son dilime kalır.
                var pay = i == dilimler.Count - 1 ? kalanAvans : ParaHesabi.Yuvarla(avansMahsubu * tutar / isTutari);
                kalanAvans -= pay;
                var dusulen = pn < 1 ? 0 : pay;
                sonuc.Add(new(planAyi, kullanilanAy, tutar, dusulen, pn,
                    ParaHesabi.Yuvarla((tutar - dusulen) * ayar.BKatsayisi * (pn - 1))));
            }
            return new(sonuc, []);
        }

        /// <summary>Eksik endeksler <paramref name="eksik"/> listesine yazılır; o durumda dönen değer kullanılmaz.</summary>
        public static decimal PnHesapla(FiyatFarkiAyari ayar, DateOnly ay, EndeksOku endeks, ISet<string> eksik)
        {
            var pn = 0m;
            foreach (var b in ayar.Bilesenler)
            {
                var temel = endeks(b.EndeksKodu, ayar.TemelAy);
                var guncel = endeks(b.EndeksKodu, ay);
                if (temel is null or <= 0) eksik.Add($"{b.EndeksKodu} {ayar.TemelAy:yyyy-MM}");
                if (guncel is null or <= 0) eksik.Add($"{b.EndeksKodu} {ay:yyyy-MM}");
                if (temel > 0 && guncel > 0) pn += b.Agirlik * guncel.Value / temel.Value;
            }
            return Math.Round(pn, PnHanesi, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Dönemin işini iş programına yayar: yapılan iş önce en eski eksik ayı kapatır. Program yoksa, düzeltme
        /// hakedişinde (eksi tutar, md. 6/9) ve programın ilerisinde işin tamamı uygulama ayına yazılır.
        /// </summary>
        public static IReadOnlyList<(DateOnly Ay, decimal Tutar)> Dilimle(
            IReadOnlyCollection<IsProgramiAyi> isProgrami, decimal oncekiKumulatif, decimal kumulatif, DateOnly uygulamaAyi)
        {
            var isTutari = kumulatif - oncekiKumulatif;
            if (isTutari == 0) return [];
            if (isTutari < 0) return [(uygulamaAyi, isTutari)];

            var dilimler = new List<(DateOnly, decimal)>();
            var dagitilan = 0m;
            var programKumulatif = 0m;
            foreach (var ay in isProgrami.Where(p => p.Ay < uygulamaAyi).OrderBy(p => p.Ay))
            {
                var baslangic = Math.Max(programKumulatif, oncekiKumulatif);
                programKumulatif += ay.Tutar;
                var tutar = Math.Min(programKumulatif, kumulatif) - baslangic;
                if (tutar <= 0) continue;
                dilimler.Add((ay.Ay, tutar));
                dagitilan += tutar;
            }
            if (isTutari - dagitilan > 0) dilimler.Add((uygulamaAyi, isTutari - dagitilan));
            return dilimler;
        }

        public static DateOnly AyBasi(DateOnly tarih) => new(tarih.Year, tarih.Month, 1);
    }
}
