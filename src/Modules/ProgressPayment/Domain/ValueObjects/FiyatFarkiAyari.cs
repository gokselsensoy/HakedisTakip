using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;

namespace Modules.ProgressPayment.Domain.ValueObjects
{
    /// <summary>
    /// Sözleşmenin fiyat farkı hükümleri. Katsayılar sözleşme yürürlüğe girdikten sonra değiştirilemez (Esaslar md. 5/3).
    /// </summary>
    public class FiyatFarkiAyari
    {
        /// <summary>Temel endeks ayı: ihale tarihinin içinde bulunduğu ay (md. 4/ı). Her zaman ayın ilk günü.</summary>
        public DateOnly TemelAy { get; private set; }

        /// <summary>Sabit katsayı B = 0,90 (md. 5/2-c).</summary>
        public decimal BKatsayisi { get; private set; }

        private readonly List<FiyatFarkiBileseni> _bilesenler = new();
        public IReadOnlyList<FiyatFarkiBileseni> Bilesenler => _bilesenler;

        private FiyatFarkiAyari() { } // EF Core

        public FiyatFarkiAyari(DateOnly temelAy, decimal bKatsayisi, IEnumerable<FiyatFarkiBileseni> bilesenler)
        {
            TemelAy = new DateOnly(temelAy.Year, temelAy.Month, 1);
            if (bKatsayisi is <= 0 or > 2) throw Hata("B katsayısı 0 ile 2 arasında olmalıdır.");
            BKatsayisi = bKatsayisi;
            _bilesenler.AddRange(bilesenler);

            if (_bilesenler.Count == 0 || _bilesenler.Sum(b => b.Agirlik) != 1m)
                throw new DomainException("Fiyat farkı ağırlık katsayılarının toplamı 1,00 olmalıdır.", DomainErrorCodes.FiyatFarkiKatsayiToplami);
            if (_bilesenler.GroupBy(b => (b.Grup, b.EndeksKodu)).Any(g => g.Count() > 1))
                throw Hata("Aynı grup ve endeks iki kez girilemez.");
        }

        private static DomainException Hata(string mesaj) => new(mesaj, DomainErrorCodes.GecersizDeger);
    }

    /// <summary>
    /// Bir girdinin ağırlığı ve bağlı olduğu endeks. Bir grup için birden çok endeks kullanılabilir (md. 5/7);
    /// o zaman grubun katsayısı satırlara nispi ağırlıklarına göre bölünür.
    /// </summary>
    public class FiyatFarkiBileseni
    {
        public GirdiGrubu Grup { get; private set; }
        public string EndeksKodu { get; private set; } = null!;
        public decimal Agirlik { get; private set; }

        private FiyatFarkiBileseni() { }

        public FiyatFarkiBileseni(GirdiGrubu grup, string endeksKodu, decimal agirlik)
        {
            if (!Enum.IsDefined(grup) || string.IsNullOrWhiteSpace(endeksKodu) || agirlik is <= 0 or > 1)
                throw new DomainException("Fiyat farkı bileşeni geçersiz.", DomainErrorCodes.GecersizDeger);
            Grup = grup;
            EndeksKodu = endeksKodu.Trim().ToUpperInvariant();
            Agirlik = agirlik;
        }
    }

    /// <summary>İş programının bir ayı: o ay yapılması öngörülen iş tutarı (KDV hariç, sözleşme fiyatlarıyla).</summary>
    public class IsProgramiAyi
    {
        public DateOnly Ay { get; private set; }
        public decimal Tutar { get; private set; }

        private IsProgramiAyi() { }

        public IsProgramiAyi(DateOnly ay, decimal tutar)
        {
            if (tutar < 0) throw new DomainException("İş programı tutarı negatif olamaz.", DomainErrorCodes.GecersizDeger);
            Ay = new DateOnly(ay.Year, ay.Month, 1);
            Tutar = Common.ParaHesabi.Yuvarla(tutar);
        }
    }
}
