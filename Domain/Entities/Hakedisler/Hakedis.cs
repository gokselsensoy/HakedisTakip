using Domain.Common;
using Domain.Entities.Sozlesmeler;
using Domain.Enums;
using Domain.Events;
using Domain.Exceptions;
using Domain.SeedWork;
using Domain.ValueObjects;

namespace Domain.Entities.Hakedisler
{
    /// <summary>
    /// Bir sözleşmenin belirli bir dönemine ait ara hakediş.
    ///
    /// Yaşam döngüsü:  Taslak --OnayaGonder--> Onayda --Onayla--> Onaylandi (kilitli)
    ///                   ^                         |
    ///                   +---------Reddet----------+
    ///
    /// Kurallar:
    ///  - Bir sözleşmede aynı anda tek bir açık (onaylanmamış) hakediş olabilir.
    ///  - Yeni hakedişin "önceki kümülatif" değerleri, bir önceki ONAYLI hakedişten gelir.
    ///  - Onaylanan hakediş hiçbir şekilde değiştirilemez.
    /// </summary>
    public class Hakedis : AuditableEntity, IAggregateRoot
    {
        public Guid SozlesmeId { get; private set; }
        public int DonemNo { get; private set; }
        public DateOnly DonemBaslangic { get; private set; }
        public DateOnly DonemBitis { get; private set; }
        public HakedisDurumu Durum { get; private set; }

        /// <summary>Hakediş oluşturulduğu andaki sözleşme oranlarının kopyası.</summary>
        public KesintiOranlari KesintiOranlari { get; private set; } = null!;

        public DateTime? OnaylanmaTarihi { get; private set; }
        public string? RedNotu { get; private set; }

        private readonly List<HakedisKalemi> _kalemler = new();
        public IReadOnlyCollection<HakedisKalemi> Kalemler => _kalemler.AsReadOnly();

        private readonly List<HakedisKesintisi> _kesintiler = new();
        public IReadOnlyCollection<HakedisKesintisi> Kesintiler => _kesintiler.AsReadOnly();

        #region Hesaplanan tutarlar

        /// <summary>Bu dönem yapılan işin bedeli (KDV hariç brüt).</summary>
        public decimal BuDonemIsTutari => _kalemler.Sum(k => k.BuDonemTutari);

        /// <summary>İşin başından bugüne yapılan toplam iş bedeli.</summary>
        public decimal KumulatifIsTutari => _kalemler.Sum(k => k.KumulatifTutar);

        public decimal KdvTutari => ParaHesabi.Yuvarla(BuDonemIsTutari * KesintiOranlari.KdvOrani);

        public decimal KdvTevkifatTutari => ParaHesabi.Yuvarla(KdvTutari * KesintiOranlari.KdvTevkifatOrani);

        public decimal TeminatKesintisi => ParaHesabi.Yuvarla(BuDonemIsTutari * KesintiOranlari.TeminatOrani);

        public decimal DigerKesintilerToplami => _kesintiler.Sum(k => k.Tutar);

        /// <summary>
        /// Taşerona ödenecek net tutar =
        ///   bu dönem iş tutarı + KDV - KDV tevkifatı - teminat kesintisi - diğer kesintiler
        /// </summary>
        public decimal NetOdenecekTutar =>
            BuDonemIsTutari + KdvTutari - KdvTevkifatTutari - TeminatKesintisi - DigerKesintilerToplami;

        #endregion

        private Hakedis() { }

        /// <summary>
        /// Sözleşmenin bir sonraki hakedişini oluşturur.
        /// </summary>
        /// <param name="sozlesme">Kalemleriyle birlikte yüklenmiş, aktif sözleşme.</param>
        /// <param name="oncekiHakedis">Sözleşmenin en son hakedişi (kalemleriyle); ilk hakedişte null.</param>
        public static Hakedis Olustur(Sozlesme sozlesme, Hakedis? oncekiHakedis, DateOnly donemBaslangic, DateOnly donemBitis)
        {
            ArgumentNullException.ThrowIfNull(sozlesme);

            if (sozlesme.Durum != SozlesmeDurumu.Aktif)
                throw new DomainException("Sadece aktif sözleşmelere hakediş yapılabilir.", DomainErrorCodes.SozlesmeAktifDegil);

            if (donemBitis < donemBaslangic)
                throw new DomainException("Dönem bitişi, başlangıçtan önce olamaz.", DomainErrorCodes.HakedisDonemGecersiz);

            if (oncekiHakedis is not null)
            {
                if (oncekiHakedis.SozlesmeId != sozlesme.Id)
                    throw new InvalidOperationException("Önceki hakediş başka bir sözleşmeye ait.");

                if (oncekiHakedis.Durum != HakedisDurumu.Onaylandi)
                    throw new DomainException(
                        "Önceki hakediş onaylanmadan yeni hakediş oluşturulamaz.",
                        DomainErrorCodes.OncekiHakedisOnaylanmamis);

                if (donemBaslangic <= oncekiHakedis.DonemBitis)
                    throw new DomainException(
                        "Yeni dönem, önceki hakediş döneminin bitişinden sonra başlamalıdır.",
                        DomainErrorCodes.HakedisDonemGecersiz);
            }

            var hakedis = new Hakedis
            {
                Id = Guid.NewGuid(),
                SozlesmeId = sozlesme.Id,
                DonemNo = (oncekiHakedis?.DonemNo ?? 0) + 1,
                DonemBaslangic = donemBaslangic,
                DonemBitis = donemBitis,
                Durum = HakedisDurumu.Taslak,
                KesintiOranlari = sozlesme.KesintiOranlari
            };

            foreach (var sk in sozlesme.Kalemler)
            {
                var oncekiKumulatif = oncekiHakedis?.Kalemler
                    .FirstOrDefault(k => k.SozlesmeKalemiId == sk.Id)?.KumulatifMiktar ?? 0m;

                hakedis._kalemler.Add(new HakedisKalemi(
                    hakedis.Id, sk.Id, sk.PozNo, sk.Tanim, sk.Birim, sk.BirimFiyat, sk.Miktar, oncekiKumulatif));
            }

            return hakedis;
        }

        /// <summary>Bir kalemin kümülatif (başlangıçtan bugüne toplam) miktarını girer.</summary>
        public void KumulatifMiktarGir(Guid hakedisKalemiId, decimal kumulatifMiktar)
        {
            DuzenlenebilirOlmali();
            var kalem = _kalemler.FirstOrDefault(k => k.Id == hakedisKalemiId)
                ?? throw new DomainException("Hakediş kalemi bulunamadı.", DomainErrorCodes.KayitBulunamadi);

            kalem.KumulatifMiktarBelirle(kumulatifMiktar);
        }

        public HakedisKesintisi KesintiEkle(HakedisKesintiTuru tur, string aciklama, decimal tutar)
        {
            DuzenlenebilirOlmali();
            var kesinti = new HakedisKesintisi(Id, tur, aciklama, tutar);
            _kesintiler.Add(kesinti);
            return kesinti;
        }

        public void KesintiKaldir(Guid kesintiId)
        {
            DuzenlenebilirOlmali();
            var kesinti = _kesintiler.FirstOrDefault(k => k.Id == kesintiId)
                ?? throw new DomainException("Kesinti bulunamadı.", DomainErrorCodes.KayitBulunamadi);
            _kesintiler.Remove(kesinti);
        }

        public void OnayaGonder()
        {
            DurumOlmali(HakedisDurumu.Taslak);

            if (_kalemler.All(k => k.BuDonemMiktari == 0) && _kesintiler.Count == 0)
                throw new DomainException("Bu dönem hiç imalat veya kesinti girilmemiş.", DomainErrorCodes.HakedisBos);

            Durum = HakedisDurumu.Onayda;
            RedNotu = null;
        }

        public void Onayla()
        {
            DurumOlmali(HakedisDurumu.Onayda);

            Durum = HakedisDurumu.Onaylandi;
            OnaylanmaTarihi = DateTime.UtcNow;

            AddDomainEvent(new HakedisOnaylandiDomainEvent(Id, SozlesmeId, DonemNo, NetOdenecekTutar));
        }

        /// <summary>Onaydaki hakedişi düzeltilmesi için taslağa geri gönderir.</summary>
        public void Reddet(string redNotu)
        {
            DurumOlmali(HakedisDurumu.Onayda);
            if (string.IsNullOrWhiteSpace(redNotu))
                throw new DomainException("Red gerekçesi yazılmalıdır.", DomainErrorCodes.GecersizDeger);

            Durum = HakedisDurumu.Taslak;
            RedNotu = redNotu.Trim();
        }

        private void DuzenlenebilirOlmali()
        {
            if (Durum != HakedisDurumu.Taslak)
                throw new DomainException("Sadece taslak hakedişler düzenlenebilir.", DomainErrorCodes.HakedisDuzenlenemez);
        }

        private void DurumOlmali(HakedisDurumu beklenen)
        {
            if (Durum != beklenen)
                throw new DomainException(
                    $"Bu işlem için hakediş '{beklenen}' durumunda olmalı (şu an: '{Durum}').",
                    DomainErrorCodes.HakedisDurumGecersiz);
        }
    }
}
