using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.ValueObjects
{
    /// <summary>
    /// Bir sözleşmenin hakediş hesap kuralları. Sözleşmede tanımlanır, her hakedişe kopyalanır (snapshot).
    /// Hesap motoru (<see cref="Hesaplama.HakedisHesaplayici"/>) yalnız bu değerleri okur; kod içinde sabit oran yoktur.
    /// Oranlar ondalık tutulur: %5 => 0.05. Kuralların kaynağı: docs/hesap-kurallari.md.
    /// </summary>
    public class HesapProfili : ValueObject
    {
        public HesapModu Mod { get; private set; }

        /// <summary>KDV oranı. Örn: 0.20</summary>
        public decimal KdvOrani { get; private set; }

        public AliciTuru AliciTuru { get; private set; }

        /// <summary>KDV'nin tevkif edilen kısmı. 4/10 => 0.40; tevkifat yoksa 0.</summary>
        public decimal KdvTevkifatOrani { get; private set; }

        /// <summary>e-Fatura tevkifat kodu (yapım işleri: 601).</summary>
        public string TevkifatKodu { get; private set; } = null!;

        /// <summary>Diğer KDV mükelleflerinde tevkifatın başladığı KDV dahil sözleşme bedeli.</summary>
        public decimal TevkifatEsigiKdvDahil { get; private set; }

        /// <summary>Gelir/kurumlar vergisi stopajı. Yıllara yaygın işte 0.05, raylı sistem vb. 0.01, değilse 0.</summary>
        public decimal StopajOrani { get; private set; }

        /// <summary>Damga vergisi oranı. Kamu: 0.00948; özelde varsayılan 0.</summary>
        public decimal DamgaVergisiOrani { get; private set; }

        /// <summary>Hakedişten kesilen teminat. Kamu: 0.03; özel: sözleşmeye göre (ör. 0.05).</summary>
        public decimal TeminatOrani { get; private set; }

        /// <summary>Verilen avans tutarı (KDV hariç). 0 ise avans yok.</summary>
        public decimal AvansTutari { get; private set; }

        /// <summary>Avans mahsup oranı = (avans / ilk sözleşme bedeli) × bu katsayı. Varsayılan 1,5.</summary>
        public decimal AvansMahsupKatsayisi { get; private set; }

        /// <summary>Gecikilen her takvim günü için ilk sözleşme bedeline uygulanan ceza oranı. 0 ise ceza yok.</summary>
        public decimal GunlukGecikmeCezasiOrani { get; private set; }

        /// <summary>Toplam gecikme cezasının ilk sözleşme bedeline oranla tavanı. 0 ise tavan yok.</summary>
        public decimal GecikmeCezasiTavanOrani { get; private set; }

        /// <summary>Fiyat farkından kesilen teminat. Kamu: 0.06; özelde 0.</summary>
        public decimal FiyatFarkiTeminatOrani { get; private set; }

        /// <summary>İş artışının ilk sözleşme bedeline oranla sınırı. Kamu birim fiyat: 0.20; 0 ise sınır yok.</summary>
        public decimal IsArtisiLimitOrani { get; private set; }

        private HesapProfili() { } // EF Core

        public HesapProfili(
            HesapModu mod,
            decimal kdvOrani,
            AliciTuru aliciTuru,
            decimal kdvTevkifatOrani,
            string? tevkifatKodu,
            decimal tevkifatEsigiKdvDahil,
            decimal stopajOrani,
            decimal damgaVergisiOrani,
            decimal teminatOrani,
            decimal avansTutari = 0,
            decimal avansMahsupKatsayisi = MevzuatVarsayilanlari.AvansMahsupKatsayisi,
            decimal gunlukGecikmeCezasiOrani = 0,
            decimal gecikmeCezasiTavanOrani = 0,
            decimal fiyatFarkiTeminatOrani = 0,
            decimal isArtisiLimitOrani = 0)
        {
            if (!Enum.IsDefined(mod)) throw Hata("Hesap modu geçersiz.");
            if (!Enum.IsDefined(aliciTuru)) throw Hata("Alıcı türü geçersiz.");
            OranKontrol(kdvOrani, "KDV oranı");
            OranKontrol(kdvTevkifatOrani, "KDV tevkifat oranı");
            OranKontrol(stopajOrani, "Stopaj oranı");
            OranKontrol(damgaVergisiOrani, "Damga vergisi oranı");
            OranKontrol(teminatOrani, "Teminat oranı");
            OranKontrol(gunlukGecikmeCezasiOrani, "Günlük gecikme cezası oranı");
            OranKontrol(gecikmeCezasiTavanOrani, "Gecikme cezası tavanı");
            OranKontrol(fiyatFarkiTeminatOrani, "Fiyat farkı teminat oranı");
            OranKontrol(isArtisiLimitOrani, "İş artışı sınırı");
            if (tevkifatEsigiKdvDahil < 0) throw Hata("Tevkifat eşiği negatif olamaz.");
            if (avansTutari < 0) throw Hata("Avans tutarı negatif olamaz.");
            if (avansMahsupKatsayisi < 1 || avansMahsupKatsayisi > 5) throw Hata("Avans mahsup katsayısı 1 ile 5 arasında olmalıdır.");

            Mod = mod;
            KdvOrani = kdvOrani;
            AliciTuru = aliciTuru;
            KdvTevkifatOrani = kdvTevkifatOrani;
            TevkifatKodu = string.IsNullOrWhiteSpace(tevkifatKodu) ? MevzuatVarsayilanlari.YapimIsiTevkifatKodu : tevkifatKodu.Trim();
            TevkifatEsigiKdvDahil = tevkifatEsigiKdvDahil;
            StopajOrani = stopajOrani;
            DamgaVergisiOrani = damgaVergisiOrani;
            TeminatOrani = teminatOrani;
            AvansTutari = ParaHesabi.Yuvarla(avansTutari);
            AvansMahsupKatsayisi = avansMahsupKatsayisi;
            GunlukGecikmeCezasiOrani = gunlukGecikmeCezasiOrani;
            GecikmeCezasiTavanOrani = gecikmeCezasiTavanOrani;
            FiyatFarkiTeminatOrani = fiyatFarkiTeminatOrani;
            IsArtisiLimitOrani = isArtisiLimitOrani;
        }

        /// <summary>
        /// Hakedişe kopyalanan profil ayrı bir nesne olmalı: aynı nesne hem sözleşmeye hem hakedişe bağlanırsa
        /// EF Core değişiklik takibi hangi satıra ait olduğunu ayıramaz.
        /// </summary>
        internal HesapProfili Kopyala() => (HesapProfili)MemberwiseClone();

        /// <summary>Özel sektör taşeron hakedişi için önerilen profil.</summary>
        public static HesapProfili Ozel(
            AliciTuru aliciTuru = AliciTuru.DigerKdvMukellefi,
            decimal teminatOrani = MevzuatVarsayilanlari.OzelTeminatOrani,
            decimal stopajOrani = 0,
            decimal avansTutari = 0) =>
            new(HesapModu.Ozel, MevzuatVarsayilanlari.KdvOrani, aliciTuru, MevzuatVarsayilanlari.YapimIsiTevkifatOrani,
                MevzuatVarsayilanlari.YapimIsiTevkifatKodu, MevzuatVarsayilanlari.TevkifatEsigiKdvDahil,
                stopajOrani, damgaVergisiOrani: 0, teminatOrani, avansTutari);

        /// <summary>Kamu yapım işi hakedişi için önerilen profil (belirlenmiş alıcı, %3 teminat, binde 9,48 damga).</summary>
        public static HesapProfili Kamu(
            decimal stopajOrani = MevzuatVarsayilanlari.YillaraYayginStopajOrani,
            decimal avansTutari = 0,
            decimal gunlukGecikmeCezasiOrani = 0,
            decimal gecikmeCezasiTavanOrani = 0) =>
            new(HesapModu.Kamu, MevzuatVarsayilanlari.KdvOrani, AliciTuru.BelirlenmisAlici, MevzuatVarsayilanlari.YapimIsiTevkifatOrani,
                MevzuatVarsayilanlari.YapimIsiTevkifatKodu, MevzuatVarsayilanlari.TevkifatEsigiKdvDahil,
                stopajOrani, MevzuatVarsayilanlari.KamuDamgaVergisiOrani, MevzuatVarsayilanlari.KamuTeminatOrani,
                avansTutari, MevzuatVarsayilanlari.AvansMahsupKatsayisi, gunlukGecikmeCezasiOrani, gecikmeCezasiTavanOrani,
                MevzuatVarsayilanlari.KamuFiyatFarkiTeminatOrani, MevzuatVarsayilanlari.KamuIsArtisiLimitOrani);

        /// <summary>
        /// Faz 1 öncesi sözleşme modelinden (yalnız teminat, KDV ve tevkifat oranı) dönüşüm. Eski davranış
        /// "tevkifat oranı girildiyse her zaman uygula" olduğu için alıcı türü belirlenmiş alıcı sayılır.
        /// </summary>
        public static HesapProfili EskiOranlardan(KesintiOranlari o) =>
            new(HesapModu.Ozel, o.KdvOrani, AliciTuru.BelirlenmisAlici, o.KdvTevkifatOrani,
                MevzuatVarsayilanlari.YapimIsiTevkifatKodu, MevzuatVarsayilanlari.TevkifatEsigiKdvDahil,
                stopajOrani: 0, damgaVergisiOrani: 0, o.TeminatOrani);

        private static void OranKontrol(decimal oran, string ad)
        {
            if (oran < 0 || oran > 1) throw Hata($"{ad} 0 ile 1 arasında olmalıdır.");
        }

        private static DomainException Hata(string mesaj) => new(mesaj, DomainErrorCodes.GecersizDeger);

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Mod;
            yield return KdvOrani;
            yield return AliciTuru;
            yield return KdvTevkifatOrani;
            yield return TevkifatKodu;
            yield return TevkifatEsigiKdvDahil;
            yield return StopajOrani;
            yield return DamgaVergisiOrani;
            yield return TeminatOrani;
            yield return AvansTutari;
            yield return AvansMahsupKatsayisi;
            yield return GunlukGecikmeCezasiOrani;
            yield return GecikmeCezasiTavanOrani;
            yield return FiyatFarkiTeminatOrani;
            yield return IsArtisiLimitOrani;
        }
    }
}
