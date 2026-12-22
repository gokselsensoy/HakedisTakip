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

        public decimal SozlesmeBedeli => _kalemler.Sum(k => k.Tutar);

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
                HesapProfili = hesapProfili ?? throw new ArgumentNullException(nameof(hesapProfili))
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
