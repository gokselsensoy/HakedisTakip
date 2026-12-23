using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Domain.Hesaplama
{
    /// <param name="Kesilen">Onaylı hakedişlerde kesilen toplam (düzeltme hakedişi azaltır).</param>
    /// <param name="Serbest">Kabul tarihlerine göre iadesi gelen kısım.</param>
    /// <param name="Bekleyen">Kalan kısmın iadesi için beklenen adım; tamamı serbestse null.</param>
    public record TeminatSatiri(TeminatTuru Tur, decimal Kesilen, decimal Serbest, decimal IadeEdilen, string? Bekleyen)
    {
        /// <summary>Yüklenicinin firmadaki teminatı.</summary>
        public decimal Bakiye => Kesilen - IadeEdilen;

        /// <summary>Şu an iade edilebilecek tutar.</summary>
        public decimal IadeEdilebilir => Math.Max(Serbest - IadeEdilen, 0);
    }

    /// <summary>
    /// Kesilen teminatın ne kadarının iade edilebileceğini hesaplar. Saf fonksiyon; kurallar docs/hesap-kurallari.md, kural 11:
    ///   Özel          : geçici kabulde oran kadar, kalanı kesin kabulde (sözleşme hükmü).
    ///   Kamu hakediş  : kesin hesap onaylanınca tamamı (birim fiyatlı iş).
    ///   Kamu fiyat f. : geçici kabulde yarısı, kesin kabulde kalanı; ikisi de SGK ilişiksizlik belgesiyle.
    /// </summary>
    public static class TeminatDefteri
    {
        public static IReadOnlyList<TeminatSatiri> Hesapla(
            HesapModu mod, OdemeKosullari kosullar, KabulTarihleri kabul,
            IEnumerable<HakedisIcmali> onayliHakedisler, IEnumerable<(TeminatTuru Tur, decimal Tutar)> iadeler)
        {
            var icmaller = onayliHakedisler.ToList();
            var iadeListesi = iadeler.ToList();
            return new[]
                {
                    Satir(TeminatTuru.Hakedis, icmaller.Sum(i => i.TeminatKesintisi)),
                    Satir(TeminatTuru.FiyatFarki, icmaller.Sum(i => i.FiyatFarkiTeminati))
                }
                .Where(s => s.Kesilen != 0 || s.IadeEdilen != 0).ToList();

            TeminatSatiri Satir(TeminatTuru tur, decimal kesilen)
            {
                kesilen = Math.Max(kesilen, 0);
                var (oran, bekleyen) = SerbestOran(mod, tur, kosullar, kabul);
                return new(tur, kesilen, oran == 1 ? kesilen : ParaHesabi.Yuvarla(kesilen * oran),
                    iadeListesi.Where(i => i.Tur == tur).Sum(i => i.Tutar), bekleyen);
            }
        }

        private static (decimal Oran, string? Bekleyen) SerbestOran(HesapModu mod, TeminatTuru tur, OdemeKosullari kosullar, KabulTarihleri k)
        {
            if (mod == HesapModu.Kamu && tur == TeminatTuru.Hakedis)
                return k.KesinHesapOnay is null ? (0, "Kesin hesabın onayı bekleniyor.") : (1, null);

            if (mod == HesapModu.Kamu && k.SgkIlisiksizlik is null)
                return (0, k.GeciciKabul is null ? "Geçici kabul ve SGK ilişiksizlik belgesi bekleniyor." : "SGK ilişiksizlik belgesi bekleniyor.");
            if (k.KesinKabul is not null) return (1, null);
            if (k.GeciciKabul is null) return (0, "Geçici kabul bekleniyor.");
            return kosullar.GeciciKabulIadeOrani == 1 ? (1, null) : (kosullar.GeciciKabulIadeOrani, "Kalanı için kesin kabul bekleniyor.");
        }
    }
}
