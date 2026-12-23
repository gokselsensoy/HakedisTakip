using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Domain.Entities.Sozlesmeler
{
    /// <summary>
    /// Ana yüklenici ile taşeron arasındaki birim fiyatlı sözleşme.
    /// Taslak iken kalemler düzenlenir; aktifleştirildikten sonra kalemler kilitlenir ve hakediş yapılabilir.
    /// </summary>
    public class Sozlesme : TenantAggregateRoot
    {
        public Guid ProjeId { get; private set; }
        public Guid TaseronId { get; private set; }
        public string SozlesmeNo { get; private set; } = null!;
        public string Konu { get; private set; } = null!;
        public DateOnly SozlesmeTarihi { get; private set; }
        public SozlesmeDurumu Durum { get; private set; }
        /// <summary>Hakediş hesap kuralları (özel/kamu, tevkifat, stopaj, damga, teminat, avans, gecikme cezası).</summary>
        public HesapProfili HesapProfili { get; private set; } = null!;

        private readonly List<SozlesmeKalemi> _kalemler = new();
        public IReadOnlyCollection<SozlesmeKalemi> Kalemler => _kalemler.AsReadOnly();

        /// <summary>Fiyat farkı hükümleri; null ise sözleşmede fiyat farkı yok.</summary>
        public FiyatFarkiAyari? FiyatFarki { get; private set; }

        private readonly List<IsProgramiAyi> _isProgrami = new();
        /// <summary>Aylık iş programı. Fiyat farkında gerideki işin hangi ayın endeksiyle hesaplanacağını belirler.</summary>
        public IReadOnlyCollection<IsProgramiAyi> IsProgrami => _isProgrami;

        /// <summary>Hakedişlerin sırayla geçeceği onay aşamaları.</summary>
        public IReadOnlyList<OnayAsamasi> OnayAsamalari { get; private set; } = [OnayAsamasi.ProjeMuduru];

        /// <summary>Ödeme vadesi, teminat iadesi ve ödeme öncesi belgeler.</summary>
        public OdemeKosullari OdemeKosullari { get; private set; } = null!;

        public DateOnly? GeciciKabulTarihi { get; private set; }
        public DateOnly? KesinHesapOnayTarihi { get; private set; }
        public DateOnly? SgkIlisiksizlikTarihi { get; private set; }
        public DateOnly? KesinKabulTarihi { get; private set; }
        public KabulTarihleri KabulTarihleri => new(GeciciKabulTarihi, KesinHesapOnayTarihi, SgkIlisiksizlikTarihi, KesinKabulTarihi);

        /// <summary>
        /// Kesin hakediş açılabilir mi? Kamuda kesin hesap onayı ve kesin kabul (YİGŞ md. 40), özelde geçici kabul aranır.
        /// </summary>
        public bool KesinHakedisAcilabilir => HesapProfili.Mod == HesapModu.Kamu
            ? KesinHesapOnayTarihi is not null && KesinKabulTarihi is not null
            : GeciciKabulTarihi is not null;

        /// <summary>Güncel bedel: onaylı iş değişiklikleri dahil.</summary>
        public decimal SozlesmeBedeli => _kalemler.Sum(k => k.Tutar);

        /// <summary>İmzalandığı andaki bedel. Avans oranı, gecikme cezası ve iş artışı sınırı buna göredir.</summary>
        public decimal IlkSozlesmeBedeli => _kalemler.Sum(k => k.IlkTutar);

        /// <summary>Net iş artışının ilk bedele oranı (eksilişte negatif).</summary>
        public decimal IsArtisiOrani => IlkSozlesmeBedeli == 0 ? 0 : SozlesmeBedeli / IlkSozlesmeBedeli - 1;

        private Sozlesme() { }

        public static Sozlesme Olustur(
            Guid projeId,
            Guid taseronId,
            string sozlesmeNo,
            string konu,
            DateOnly sozlesmeTarihi,
            KesintiOranlari kesintiOranlari) =>
            Olustur(projeId, taseronId, sozlesmeNo, konu, sozlesmeTarihi,
                HesapProfili.EskiOranlardan(kesintiOranlari ?? throw new ArgumentNullException(nameof(kesintiOranlari))));

        public static Sozlesme Olustur(
            Guid projeId,
            Guid taseronId,
            string sozlesmeNo,
            string konu,
            DateOnly sozlesmeTarihi,
            HesapProfili hesapProfili)
        {
            if (projeId == Guid.Empty || taseronId == Guid.Empty)
                throw new DomainException("Proje ve taşeron seçilmelidir.", DomainErrorCodes.GecersizDeger);
            if (string.IsNullOrWhiteSpace(sozlesmeNo) || string.IsNullOrWhiteSpace(konu))
                throw new DomainException("Sözleşme no ve konu boş olamaz.", DomainErrorCodes.GecersizDeger);

            return new Sozlesme
            {
                Id = Guid.NewGuid(),
                ProjeId = projeId,
                TaseronId = taseronId,
                SozlesmeNo = sozlesmeNo.Trim(),
                Konu = konu.Trim(),
                SozlesmeTarihi = sozlesmeTarihi,
                Durum = SozlesmeDurumu.Taslak,
                HesapProfili = hesapProfili ?? throw new ArgumentNullException(nameof(hesapProfili)),
                OdemeKosullari = OdemeKosullari.Varsayilan(hesapProfili.Mod)
            };
        }

        public SozlesmeKalemi KalemEkle(string pozNo, string tanim, string birim, decimal miktar, decimal birimFiyat)
        {
            TaslakOlmali();
            PozNoBenzersizOlmali(pozNo, haricKalemId: null);

            var kalem = new SozlesmeKalemi(Id, pozNo, tanim, birim, miktar, birimFiyat);
            _kalemler.Add(kalem);
            return kalem;
        }

        public void KalemGuncelle(Guid kalemId, string pozNo, string tanim, string birim, decimal miktar, decimal birimFiyat)
        {
            TaslakOlmali();
            var kalem = KalemBul(kalemId);
            PozNoBenzersizOlmali(pozNo, haricKalemId: kalemId);
            kalem.Guncelle(pozNo, tanim, birim, miktar, birimFiyat);
        }

        public void KalemSil(Guid kalemId)
        {
            TaslakOlmali();
            _kalemler.Remove(KalemBul(kalemId));
        }

        /// <summary>Katsayılar ve temel ay yürürlükteki sözleşmede değiştirilemez (Esaslar md. 5/3 ve 6/1).</summary>
        public void FiyatFarkiBelirle(FiyatFarkiAyari? ayar)
        {
            TaslakOlmali();
            FiyatFarki = ayar;
        }

        public void OnayAsamalariBelirle(IEnumerable<OnayAsamasi> asamalar)
        {
            TaslakOlmali();
            var sirali = asamalar.Distinct().Order().ToList();
            if (sirali.Count == 0 || !sirali.All(Enum.IsDefined))
                throw new DomainException("En az bir onay aşaması seçilmelidir.", DomainErrorCodes.GecersizDeger);
            OnayAsamalari = sirali;
        }

        /// <summary>
        /// İş programını değiştirir. Süre uzatımında revize edilebildiği için aktif sözleşmede de açıktır (md. 7/4);
        /// hesaplanmış fiyat farkları hakedişe kopyalandığından etkilenmez.
        /// </summary>
        public void IsProgramiBelirle(IEnumerable<IsProgramiAyi> aylar)
        {
            var yeni = aylar.OrderBy(a => a.Ay).ToList();
            if (yeni.Select(a => a.Ay).Distinct().Count() != yeni.Count)
                throw new DomainException("İş programında aynı ay iki kez girilemez.", DomainErrorCodes.GecersizDeger);
            _isProgrami.Clear();
            _isProgrami.AddRange(yeni);
        }

        /// <summary>
        /// Vade ve belge hükümleri ek protokolle değişebildiği için aktif sözleşmede de açıktır; yapılmış ödemeleri etkilemez.
        /// </summary>
        public void OdemeKosullariBelirle(OdemeKosullari kosullar) =>
            OdemeKosullari = kosullar ?? throw new ArgumentNullException(nameof(kosullar));

        /// <summary>Kapanış adımlarının tarihlerini belirler. Kesin hesap ve kesin kabul, geçici kabulden önce olamaz.</summary>
        public void KabulTarihleriBelirle(KabulTarihleri k)
        {
            if (Durum != SozlesmeDurumu.Aktif)
                throw new DomainException("Kabul tarihleri yalnız aktif sözleşmeye girilir.", DomainErrorCodes.SozlesmeAktifDegil);
            if (k.GeciciKabul < SozlesmeTarihi)
                throw new DomainException("Geçici kabul sözleşme tarihinden önce olamaz.", DomainErrorCodes.KabulTarihleriGecersiz);
            foreach (var sonraki in new[] { k.KesinHesapOnay, k.SgkIlisiksizlik, k.KesinKabul })
                if (sonraki is not null && (k.GeciciKabul is null || sonraki < k.GeciciKabul))
                    throw new DomainException("Önce geçici kabul yapılır; diğer adımlar ondan önce olamaz.", DomainErrorCodes.KabulTarihleriGecersiz);

            GeciciKabulTarihi = k.GeciciKabul;
            KesinHesapOnayTarihi = k.KesinHesapOnay;
            SgkIlisiksizlikTarihi = k.SgkIlisiksizlik;
            KesinKabulTarihi = k.KesinKabul;
        }

        /// <summary>Onaylanan iş değişikliğini sözleşme miktarlarına uygular ve değişikliği kilitler.</summary>
        /// <param name="yapilanMiktarlar">Kalem bazında bugüne kadar hakedişe girmiş kümülatif miktar.</param>
        public void DegisiklikUygula(IsDegisikligi degisiklik, IReadOnlyDictionary<Guid, decimal> yapilanMiktarlar)
        {
            if (Durum != SozlesmeDurumu.Aktif)
                throw new DomainException("İş değişikliği yalnız aktif sözleşmeye uygulanır.", DomainErrorCodes.SozlesmeAktifDegil);
            if (degisiklik.SozlesmeId != Id)
                throw new InvalidOperationException("İş değişikliği başka bir sözleşmeye ait.");
            degisiklik.TaslakOlmali();
            if (degisiklik.Satirlar.Count == 0)
                throw new DomainException("Satırı olmayan iş değişikliği onaylanamaz.", DomainErrorCodes.IsDegisikligiBos);

            foreach (var satir in degisiklik.Satirlar)
            {
                if (_kalemler.FirstOrDefault(k => string.Equals(k.PozNo, satir.PozNo, StringComparison.OrdinalIgnoreCase)) is { } kalem)
                {
                    // Sözleşmedeki pozun fiyatı iş artışında da aynı kalır.
                    if (satir.BirimFiyat != kalem.BirimFiyat)
                        throw new DomainException($"{kalem.PozNo} sözleşme fiyatıyla yapılmalıdır.", DomainErrorCodes.PozFiyatiUyusmuyor);
                    kalem.MiktarDegistir(satir.MiktarFarki);
                    if (kalem.Miktar < yapilanMiktarlar.GetValueOrDefault(kalem.Id))
                        throw new DomainException($"{kalem.PozNo} yapılan miktarın altına indirilemez.", DomainErrorCodes.EksilisYapilanIsiAsiyor);
                }
                else
                {
                    if (satir.BirimFiyat <= 0)
                        throw new DomainException($"{satir.PozNo} için yeni birim fiyat belirlenmemiş.", DomainErrorCodes.YeniPozFiyatiYok);
                    var yeni = new SozlesmeKalemi(Id, satir.PozNo, satir.Tanim, satir.Birim, satir.MiktarFarki, satir.BirimFiyat);
                    yeni.SonradanEklendi();
                    _kalemler.Add(yeni);
                }
            }

            if (HesapProfili.IsArtisiLimitOrani > 0 && degisiklik.NetTutar > 0 && IsArtisiOrani > HesapProfili.IsArtisiLimitOrani)
                throw new DomainException("İş artışı sözleşmedeki sınırı aşıyor.", DomainErrorCodes.IsArtisiLimiti);

            degisiklik.OnaylandiIsaretle();
        }

        /// <summary>Sözleşmeyi yürürlüğe alır. Bundan sonra kalemler değiştirilemez, hakediş yapılabilir.</summary>
        public void Aktiflestir()
        {
            TaslakOlmali();
            if (_kalemler.Count == 0)
                throw new DomainException("Kalemi olmayan sözleşme aktifleştirilemez.", DomainErrorCodes.SozlesmeKalemiYok);

            Durum = SozlesmeDurumu.Aktif;
        }

        private void TaslakOlmali()
        {
            if (Durum != SozlesmeDurumu.Taslak)
                throw new DomainException("Sadece taslak sözleşmelerin kalemleri değiştirilebilir.", DomainErrorCodes.SozlesmeTaslakDegil);
        }

        private void PozNoBenzersizOlmali(string pozNo, Guid? haricKalemId)
        {
            var normalize = pozNo?.Trim();
            if (_kalemler.Any(k => k.Id != haricKalemId && string.Equals(k.PozNo, normalize, StringComparison.OrdinalIgnoreCase)))
                throw new DomainException($"'{normalize}' poz numarası bu sözleşmede zaten var.", DomainErrorCodes.PozNoTekrar);
        }

        private SozlesmeKalemi KalemBul(Guid kalemId) =>
            _kalemler.FirstOrDefault(k => k.Id == kalemId)
            ?? throw new DomainException("Sözleşme kalemi bulunamadı.", DomainErrorCodes.KayitBulunamadi);
    }
}
