using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Hakedisler
{
    /// <summary>
    /// Hakedişteki bir poz satırı. Sözleşme kalemi bilgileri (poz, birim fiyat, miktar) hakediş anında
    /// kopyalanır (snapshot); böylece onaylanmış bir hakediş sonradan hiçbir değişiklikten etkilenmez.
    ///
    /// Hakedişin temel kuralı: miktarlar HER ZAMAN KÜMÜLATİF girilir (işin başından bugüne toplam).
    /// Bu dönemin miktarı = kümülatif - önceki kümülatif.
    /// </summary>
    public class HakedisKalemi : Entity
    {
        public Guid HakedisId { get; private set; }
        public Guid SozlesmeKalemiId { get; private set; }

        public string PozNo { get; private set; } = null!;
        public string Tanim { get; private set; } = null!;
        public string Birim { get; private set; } = null!;
        public decimal BirimFiyat { get; private set; }
        public decimal SozlesmeMiktari { get; private set; }

        /// <summary>Bir önceki onaylı hakedişteki kümülatif miktar (ilk hakedişte 0).</summary>
        public decimal OncekiKumulatifMiktar { get; private set; }

        /// <summary>İşin başından bu hakediş dönemi sonuna kadar yapılan toplam miktar.</summary>
        public decimal KumulatifMiktar { get; private set; }

        public decimal BuDonemMiktari => KumulatifMiktar - OncekiKumulatifMiktar;

        public decimal OncekiTutar => ParaHesabi.Yuvarla(OncekiKumulatifMiktar * BirimFiyat);
        public decimal KumulatifTutar => ParaHesabi.Yuvarla(KumulatifMiktar * BirimFiyat);

        /// <summary>
        /// Kümülatif tutar farkı olarak hesaplanır (miktar farkı × fiyat değil). Böylece dönem tutarlarının
        /// toplamı, kuruş yuvarlaması dahil, her zaman kümülatif tutara eşit olur.
        /// </summary>
        public decimal BuDonemTutari => KumulatifTutar - OncekiTutar;

        /// <summary>Sözleşme miktarının yüzde kaçının gerçekleştiği (0-100).</summary>
        public decimal GerceklesmeYuzdesi => SozlesmeMiktari == 0 ? 0 : Math.Round(KumulatifMiktar / SozlesmeMiktari * 100, 2);

        private HakedisKalemi() { }

        internal HakedisKalemi(
            Guid hakedisId,
            Guid sozlesmeKalemiId,
            string pozNo,
            string tanim,
            string birim,
            decimal birimFiyat,
            decimal sozlesmeMiktari,
            decimal oncekiKumulatifMiktar)
        {
            Id = Guid.NewGuid();
            HakedisId = hakedisId;
            SozlesmeKalemiId = sozlesmeKalemiId;
            PozNo = pozNo;
            Tanim = tanim;
            Birim = birim;
            BirimFiyat = birimFiyat;
            SozlesmeMiktari = sozlesmeMiktari;
            OncekiKumulatifMiktar = oncekiKumulatifMiktar;
            // Yeni hakediş "bu dönem hiç iş yapılmamış" olarak başlar.
            KumulatifMiktar = oncekiKumulatifMiktar;
        }

        /// <summary>Onaylanan iş değişikliğinden sonra taslak hakedişteki sözleşme miktarını yeniler.</summary>
        internal void SozlesmeMiktariYenile(decimal miktar) => SozlesmeMiktari = miktar;

        internal void KumulatifMiktarBelirle(decimal kumulatifMiktar)
        {
            if (kumulatifMiktar < 0)
                throw new DomainException("Kümülatif miktar negatif olamaz.", DomainErrorCodes.GecersizDeger);

            // Kümülatif miktarın öncekinden az girilmesine izin verilir: önceki dönemlerdeki
            // fazla ölçümlerin düzeltilmesi hakedişte bu şekilde yapılır (bu dönem miktarı eksi çıkar).

            // Sözleşme miktarını aşan imalat önce onaylı bir iş değişikliği (IsDegisikligi) gerektirir.
            if (kumulatifMiktar > SozlesmeMiktari)
                throw new DomainException(
                    $"{PozNo} pozunda kümülatif miktar ({kumulatifMiktar}) sözleşme miktarını ({SozlesmeMiktari}) aşamaz.",
                    DomainErrorCodes.SozlesmeMiktariAsildi);

            KumulatifMiktar = kumulatifMiktar;
        }
    }
}
