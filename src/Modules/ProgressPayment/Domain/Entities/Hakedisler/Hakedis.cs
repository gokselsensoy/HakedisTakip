using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Events;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;
using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Domain.Entities.Hakedisler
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
    public class Hakedis : AuditableEntity, IAggregateRoot, ITenantEntity
    {
        public Guid TenantId { get; private set; }
        public Guid SozlesmeId { get; private set; }
        public int DonemNo { get; private set; }
        public DateOnly DonemBaslangic { get; private set; }
        public DateOnly DonemBitis { get; private set; }
        public HakedisDurumu Durum { get; private set; }

        /// <summary>Hakediş oluşturulduğu andaki sözleşme hesap kurallarının kopyası (sonradan sözleşme değişse de bu hakediş değişmez).</summary>
        public HesapProfili HesapProfili { get; private set; } = null!;

        /// <summary>Hakediş oluşturulduğu andaki sözleşme bedeli (KDV hariç). Avans mahsup oranı ve gecikme cezası buna göre.</summary>
        public decimal IlkSozlesmeBedeli { get; private set; }

        /// <summary>Önceki hakedişlerde cezalandırılmış toplam gecikme günü.</summary>
        public int OncekiGecikmeGunu { get; private set; }

        /// <summary>Bu dönemde cezalandırılacak gecikme günü.</summary>
        public int GecikmeGunu { get; private set; }

        public DateTime? OnaylanmaTarihi { get; private set; }
        public string? RedNotu { get; private set; }

        private readonly List<HakedisKalemi> _kalemler = new();
        public IReadOnlyCollection<HakedisKalemi> Kalemler => _kalemler.AsReadOnly();

        private readonly List<HakedisKesintisi> _kesintiler = new();
        public IReadOnlyCollection<HakedisKesintisi> Kesintiler => _kesintiler.AsReadOnly();

        #region Hesaplanan tutarlar

        /// <summary>
        /// Hesap motorunun girdisi. Tutarlar veritabanında saklanmaz; her okumada kalemlerden ve profilden yeniden hesaplanır.
        /// </summary>
        public HakedisHesapGirdisi HesapGirdisi => new(
            HesapProfili,
            OncekiKumulatifIsTutari: _kalemler.Sum(k => k.OncekiTutar),
            KumulatifIsTutari: _kalemler.Sum(k => k.KumulatifTutar),
            IlkSozlesmeBedeli: IlkSozlesmeBedeli,
            GuncelSozlesmeBedeli: null,
            OncekiGecikmeGunu: OncekiGecikmeGunu,
            BuDonemGecikmeGunu: GecikmeGunu,
            ElleKesintiler: _kesintiler.Select(k => new ElleKesinti(k.Tur, k.Aciklama, k.Tutar)).ToList());

        /// <summary>Hakediş icmali (tüm tutarlar ve rapor satırları).</summary>
        public HakedisIcmali Icmal => HakedisHesaplayici.Hesapla(HesapGirdisi);

        /// <summary>Bu dönem yapılan işin bedeli (KDV hariç brüt).</summary>
        public decimal BuDonemIsTutari => _kalemler.Sum(k => k.BuDonemTutari);

        /// <summary>İşin başından bugüne yapılan toplam iş bedeli.</summary>
        public decimal KumulatifIsTutari => _kalemler.Sum(k => k.KumulatifTutar);

        public decimal KdvTutari => Icmal.KdvTutari;

        /// <summary>Tevkif edilen KDV (eşik altı özel işte 0).</summary>
        public decimal KdvTevkifatTutari => Icmal.TevkifEdilenKdv;

        public decimal TeminatKesintisi => Icmal.TeminatKesintisi;

        /// <summary>Elle girilen kesintilerin toplamı.</summary>
        public decimal DigerKesintilerToplami => _kesintiler.Sum(k => k.Tutar);

        /// <summary>Ödenecek tutar = tahakkuk (iş + KDV) − tüm kesintiler. Ayrıntı: <see cref="HakedisHesaplayici"/>.</summary>
        public decimal NetOdenecekTutar => Icmal.NetOdenecekTutar;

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
                HesapProfili = sozlesme.HesapProfili.Kopyala(),
                IlkSozlesmeBedeli = sozlesme.SozlesmeBedeli,
                OncekiGecikmeGunu = oncekiHakedis is null ? 0 : oncekiHakedis.OncekiGecikmeGunu + oncekiHakedis.GecikmeGunu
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

        /// <summary>Bu dönemde cezalandırılacak gecikme gününü girer (ceza profildeki günlük orana göre hesaplanır).</summary>
        public void GecikmeGunuGir(int gun)
        {
            DuzenlenebilirOlmali();
            if (gun < 0 || gun > 3650)
                throw new DomainException("Gecikme günü 0 ile 3650 arasında olmalıdır.", DomainErrorCodes.GecersizDeger);
            if (gun > 0 && HesapProfili.GunlukGecikmeCezasiOrani == 0)
                throw new DomainException("Sözleşmede günlük gecikme cezası oranı tanımlı değil.", DomainErrorCodes.GecikmeCezasiTanimsiz);
            GecikmeGunu = gun;
        }

        public HakedisKesintisi KesintiEkle(HakedisKesintiTuru tur, string aciklama, decimal tutar)
        {
            DuzenlenebilirOlmali();
            if (tur == HakedisKesintiTuru.AvansMahsubu && HesapProfili.AvansTutari > 0)
                throw new DomainException(
                    "Sözleşmede avans tanımlı; avans mahsubu otomatik hesaplanır, elle eklenemez.",
                    DomainErrorCodes.AvansMahsubuOtomatik);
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

            if (_kalemler.All(k => k.BuDonemMiktari == 0) && _kesintiler.Count == 0 && GecikmeGunu == 0)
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
