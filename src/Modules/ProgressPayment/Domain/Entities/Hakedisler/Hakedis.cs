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
    /// Bir sözleşmenin belirli bir dönemine ait hakediş. Sonuncusu kesin hakediştir; ondan sonra yenisi açılamaz.
    ///
    /// Yaşam döngüsü:  Taslak --OnayaGonder--> Onayda --Onayla--> Onaylandi (kilitli)
    ///                   ^                         |
    ///                   +---------Reddet----------+
    ///
    /// Kurallar:
    ///  - Bir sözleşmede aynı anda tek bir açık (onaylanmamış) hakediş olabilir.
    ///  - Yeni hakedişin "önceki kümülatif" değerleri, bir önceki ONAYLI hakedişten gelir.
    ///  - Onaylanan hakediş hiçbir şekilde değiştirilemez.
    ///  - Sözleşmede birden çok onay aşaması varsa hakediş, son aşama onaylayana kadar "Onayda" kalır; red her aşamada
    ///    taslağa döndürür ve zincir baştan başlar.
    ///  - Metraj satırı olan kalemin miktarı elle girilemez; satırların toplamıdır.
    /// </summary>
    public class Hakedis : AuditableEntity, IAggregateRoot, ITenantEntity
    {
        public Guid TenantId { get; private set; }
        public Guid SozlesmeId { get; private set; }
        public int DonemNo { get; private set; }
        public DateOnly DonemBaslangic { get; private set; }
        public DateOnly DonemBitis { get; private set; }
        public HakedisDurumu Durum { get; private set; }

        /// <summary>Sözleşmenin son hakedişi: hesabı kapatır.</summary>
        public bool Kesin { get; private set; }

        /// <summary>Kesin kabulden sonra açılan kesin hakedişte yeni teminat kesilmez.</summary>
        public bool TeminatKesilmez { get; private set; }

        /// <summary>Hakediş oluşturulduğu andaki sözleşme hesap kurallarının kopyası (sonradan sözleşme değişse de bu hakediş değişmez).</summary>
        public HesapProfili HesapProfili { get; private set; } = null!;

        /// <summary>Hakediş oluşturulduğu andaki sözleşme bedeli (KDV hariç). Avans mahsup oranı ve gecikme cezası buna göre.</summary>
        public decimal IlkSozlesmeBedeli { get; private set; }

        /// <summary>İş değişiklikleri dahil sözleşme bedeli. Tevkifat eşiği buna göre. Faz 3 öncesi hakedişlerde null.</summary>
        public decimal? GuncelSozlesmeBedeli { get; private set; }

        /// <summary>Sözleşmede fiyat farkı var mı (oluşturulduğu andaki hali)?</summary>
        public bool FiyatFarkiVar { get; private set; }

        /// <summary>Önceki hakedişlerde ödenen toplam fiyat farkı.</summary>
        public decimal OncekiFiyatFarki { get; private set; }

        public IReadOnlyList<OnayAsamasi> OnayAsamalari { get; private set; } = [OnayAsamasi.ProjeMuduru];
        public int TamamlananAsamaSayisi { get; private set; }

        /// <summary>Onay bekleyen aşama; hakediş onayda değilse null.</summary>
        public OnayAsamasi? BekleyenAsama => Durum == HakedisDurumu.Onayda ? OnayAsamalari[TamamlananAsamaSayisi] : null;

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

        private readonly List<HakedisOnayKaydi> _onayKayitlari = new();
        public IReadOnlyCollection<HakedisOnayKaydi> OnayKayitlari => _onayKayitlari.AsReadOnly();

        private readonly List<HakedisFiyatFarki> _fiyatFarklari = new();
        public IReadOnlyCollection<HakedisFiyatFarki> FiyatFarklari => _fiyatFarklari.AsReadOnly();

        private readonly List<MetrajSatiri> _metrajSatirlari = new();
        public IReadOnlyCollection<MetrajSatiri> MetrajSatirlari => _metrajSatirlari.AsReadOnly();

        #region Hesaplanan tutarlar

        /// <summary>
        /// Hesap motorunun girdisi. Tutarlar veritabanında saklanmaz; her okumada kalemlerden ve profilden yeniden hesaplanır.
        /// </summary>
        public HakedisHesapGirdisi HesapGirdisi => new(
            HesapProfili,
            OncekiKumulatifIsTutari: _kalemler.Sum(k => k.OncekiTutar),
            KumulatifIsTutari: _kalemler.Sum(k => k.KumulatifTutar),
            IlkSozlesmeBedeli: IlkSozlesmeBedeli,
            GuncelSozlesmeBedeli: GuncelSozlesmeBedeli,
            OncekiGecikmeGunu: OncekiGecikmeGunu,
            BuDonemGecikmeGunu: GecikmeGunu,
            ElleKesintiler: _kesintiler.Select(k => new ElleKesinti(k.Tur, k.Aciklama, k.Tutar)).ToList(),
            FiyatFarkiTutari: FiyatFarkiVar ? FiyatFarkiTutari : null,
            OncekiFiyatFarki: OncekiFiyatFarki,
            Kesin: Kesin,
            TeminatKesilmez: TeminatKesilmez);

        /// <summary>Hakediş icmali (tüm tutarlar ve rapor satırları).</summary>
        public HakedisIcmali Icmal
        {
            get
            {
                var icmal = HakedisHesaplayici.Hesapla(HesapGirdisi);
                return FiyatFarkiBekliyor
                    ? icmal with
                    {
                        Uyarilar = [.. icmal.Uyarilar, "Bu dönemin fiyat farkı hesaplanmadı: gerekli endekslerin tamamı girilmemiş. " +
                            (Kesin ? "Kesin hakediş endeksler girilmeden onaya gönderilemez." : "Endeksler girilince sonraki taslak hakedişte ayrıca hesaplanır.")]
                    }
                    : icmal;
            }
        }

        public decimal FiyatFarkiTutari => _fiyatFarklari.Sum(f => f.Tutar);

        /// <summary>Bu dönemde iş var ama kendi dönemine ait fiyat farkı satırı yok (endeks eksik).</summary>
        public bool FiyatFarkiBekliyor => FiyatFarkiVar && BuDonemIsTutari != 0 && _fiyatFarklari.All(f => f.KaynakDonemNo != DonemNo);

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
        /// <param name="kesin">Son hakediş mi? Kapanış adımları tamamlanmış olmalıdır.</param>
        public static Hakedis Olustur(Sozlesme sozlesme, Hakedis? oncekiHakedis, DateOnly donemBaslangic, DateOnly donemBitis, bool kesin = false)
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

                if (oncekiHakedis.Kesin)
                    throw new DomainException("Kesin hakedişi onaylanan sözleşmeye yeni hakediş yapılamaz.", DomainErrorCodes.SozlesmeKapandi);

                if (donemBaslangic <= oncekiHakedis.DonemBitis)
                    throw new DomainException(
                        "Yeni dönem, önceki hakediş döneminin bitişinden sonra başlamalıdır.",
                        DomainErrorCodes.HakedisDonemGecersiz);
            }

            if (kesin && !sozlesme.KesinHakedisAcilabilir)
                throw new DomainException("Kesin hakediş için kapanış adımları tamamlanmalıdır.", DomainErrorCodes.KesinHakedisKosuluEksik);

            var hakedis = new Hakedis
            {
                Id = Guid.NewGuid(),
                SozlesmeId = sozlesme.Id,
                DonemNo = (oncekiHakedis?.DonemNo ?? 0) + 1,
                DonemBaslangic = donemBaslangic,
                DonemBitis = donemBitis,
                Durum = HakedisDurumu.Taslak,
                Kesin = kesin,
                TeminatKesilmez = kesin && sozlesme.KesinKabulTarihi is not null,
                HesapProfili = sozlesme.HesapProfili.Kopyala(),
                IlkSozlesmeBedeli = sozlesme.IlkSozlesmeBedeli,
                GuncelSozlesmeBedeli = sozlesme.SozlesmeBedeli,
                FiyatFarkiVar = sozlesme.FiyatFarki is not null,
                OncekiFiyatFarki = oncekiHakedis is null ? 0 : oncekiHakedis.OncekiFiyatFarki + oncekiHakedis.FiyatFarkiTutari,
                OnayAsamalari = [.. sozlesme.OnayAsamalari],
                OncekiGecikmeGunu = oncekiHakedis is null ? 0 : oncekiHakedis.OncekiGecikmeGunu + oncekiHakedis.GecikmeGunu
            };

            foreach (var sk in sozlesme.Kalemler.Where(k => k.Miktar > 0 || oncekiHakedis?.Kalemler.Any(o => o.SozlesmeKalemiId == k.Id) == true))
            {
                var oncekiKumulatif = oncekiHakedis?.Kalemler
                    .FirstOrDefault(k => k.SozlesmeKalemiId == sk.Id)?.KumulatifMiktar ?? 0m;

                hakedis._kalemler.Add(new HakedisKalemi(
                    hakedis.Id, sk.Id, sk.PozNo, sk.Tanim, sk.Birim, sk.BirimFiyat, sk.Miktar, oncekiKumulatif));
            }

            return hakedis;
        }

        /// <summary>Onaylanan iş değişikliğini taslak hakedişe yansıtır: miktarları yeniler, yeni pozları ekler.</summary>
        public void SozlesmeyiYansit(Sozlesme sozlesme)
        {
            DuzenlenebilirOlmali();
            GuncelSozlesmeBedeli = sozlesme.SozlesmeBedeli;
            foreach (var sk in sozlesme.Kalemler)
            {
                if (_kalemler.FirstOrDefault(k => k.SozlesmeKalemiId == sk.Id) is { } kalem)
                    kalem.SozlesmeMiktariYenile(sk.Miktar);
                else if (sk.Miktar > 0)
                    _kalemler.Add(new HakedisKalemi(Id, sk.Id, sk.PozNo, sk.Tanim, sk.Birim, sk.BirimFiyat, sk.Miktar, 0));
            }
        }

        /// <summary>
        /// Kalemin bu dönemki metraj cetvelini verilen satırlarla değiştirir ve miktarı satırların toplamına eşitler.
        /// Boş liste metrajı kaldırır; kalem "bu dönem iş yok" durumuna döner.
        /// </summary>
        public void MetrajKaydet(Guid hakedisKalemiId, IReadOnlyList<MetrajGirdisi> satirlar)
        {
            DuzenlenebilirOlmali();
            var kalem = KalemBul(hakedisKalemiId);
            var yeni = satirlar.Select((s, i) => new MetrajSatiri(Id, hakedisKalemiId, i + 1, s)).ToList();
            kalem.KumulatifMiktarBelirle(kalem.OncekiKumulatifMiktar + yeni.Sum(s => s.Miktar));
            _metrajSatirlari.RemoveAll(s => s.HakedisKalemiId == hakedisKalemiId);
            _metrajSatirlari.AddRange(yeni);
        }

        /// <summary>Fiyat farkı satırlarını yeniler. Miktar her değiştiğinde ve onaya gönderilirken yeniden hesaplanır.</summary>
        public void FiyatFarklariniBelirle(IEnumerable<FiyatFarkiSatiri> satirlar)
        {
            DuzenlenebilirOlmali();
            _fiyatFarklari.Clear();
            _fiyatFarklari.AddRange(satirlar.Select(s => new HakedisFiyatFarki(Id, s.Tur, s.KaynakDonemNo, s.Dilim)));
        }

        /// <summary>
        /// Bu hakedişin kesin fiyat farkı kendisinde veya (endeks sonradan yayımlandıysa) sonraki bir hakedişte
        /// hesaplanmış mı? Geçici hesap kesin sayılmaz.
        /// </summary>
        public bool FiyatFarkiKesinlesti(IEnumerable<Hakedis> sonrakiler) =>
            _fiyatFarklari.Any(f => f.Tur == FiyatFarkiSatirTuru.Kesin) ||
            sonrakiler.Any(h => h._fiyatFarklari.Any(f => f.Tur == FiyatFarkiSatirTuru.SonradanHesaplanan && f.KaynakDonemNo == DonemNo));

        /// <summary>Taslak değilse hata verir; hakedişe bağlı ama ayrı tutulan kayıtlar (ek dosyalar) için.</summary>
        public void TaslakOlmali() => DuzenlenebilirOlmali();

        public void OnayliOlmali() => DurumOlmali(HakedisDurumu.Onaylandi);

        private HakedisKalemi KalemBul(Guid id) => _kalemler.FirstOrDefault(k => k.Id == id)
            ?? throw new DomainException("Hakediş kalemi bulunamadı.", DomainErrorCodes.KayitBulunamadi);

        /// <summary>Bir kalemin kümülatif (başlangıçtan bugüne toplam) miktarını girer.</summary>
        public void KumulatifMiktarGir(Guid hakedisKalemiId, decimal kumulatifMiktar)
        {
            DuzenlenebilirOlmali();
            var kalem = KalemBul(hakedisKalemiId);
            if (_metrajSatirlari.Any(s => s.HakedisKalemiId == hakedisKalemiId))
                throw new DomainException($"{kalem.PozNo} miktarı metraj cetvelinden gelir.", DomainErrorCodes.MetrajliKalem);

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

        public void OnayaGonder(Onaylayan? kim = null)
        {
            DurumOlmali(HakedisDurumu.Taslak);

            // Kesin hakediş yeni iş olmadan da hesabı kapatır.
            if (!Kesin && _kalemler.All(k => k.BuDonemMiktari == 0) && _kesintiler.Count == 0 && GecikmeGunu == 0 && FiyatFarkiTutari == 0)
                throw new DomainException("Bu dönem hiç imalat veya kesinti girilmemiş.", DomainErrorCodes.HakedisBos);

            Durum = HakedisDurumu.Onayda;
            RedNotu = null;
            TamamlananAsamaSayisi = 0;
            KayitEkle(OnayIslemi.OnayaGonderildi, null, kim, null);
        }

        /// <summary>Bekleyen aşamayı onaylar; son aşamaysa hakedişi kesinleştirip kilitler.</summary>
        public void Onayla(Onaylayan? kim = null)
        {
            DurumOlmali(HakedisDurumu.Onayda);
            var asama = AsamaYetkisiOlmali(kim);

            KayitEkle(OnayIslemi.Onaylandi, asama, kim, null);
            if (++TamamlananAsamaSayisi < OnayAsamalari.Count) return;

            Durum = HakedisDurumu.Onaylandi;
            OnaylanmaTarihi = DateTime.UtcNow;

            AddDomainEvent(new HakedisOnaylandiDomainEvent(Id, SozlesmeId, DonemNo, NetOdenecekTutar));
        }

        /// <summary>Onaydaki hakedişi düzeltilmesi için taslağa geri gönderir.</summary>
        public void Reddet(string redNotu, Onaylayan? kim = null)
        {
            DurumOlmali(HakedisDurumu.Onayda);
            var asama = AsamaYetkisiOlmali(kim);
            if (string.IsNullOrWhiteSpace(redNotu))
                throw new DomainException("Red gerekçesi yazılmalıdır.", DomainErrorCodes.GecersizDeger);

            Durum = HakedisDurumu.Taslak;
            RedNotu = redNotu.Trim();
            TamamlananAsamaSayisi = 0;
            KayitEkle(OnayIslemi.Reddedildi, asama, kim, RedNotu);
        }

        private OnayAsamasi AsamaYetkisiOlmali(Onaylayan? kim)
        {
            var asama = BekleyenAsama!.Value;
            if (!(kim ?? Onaylayan.Sistem).Asamalar.Contains(asama))
                throw new ForbiddenOperationException($"Hakediş '{asama}' onayı bekliyor.", DomainErrorCodes.OnayYetkisiYok);
            return asama;
        }

        private void KayitEkle(OnayIslemi islem, OnayAsamasi? asama, Onaylayan? kim, string? not) =>
            _onayKayitlari.Add(new HakedisOnayKaydi(Id, _onayKayitlari.Count + 1, islem, asama, kim ?? Onaylayan.Sistem, not));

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
