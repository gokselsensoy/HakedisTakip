using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;

namespace Modules.ProgressPayment.Domain.Entities.Odemeler
{
    /// <summary>
    /// Onaylı bir hakedişin ödeme dosyası: fatura, tahakkuk, ödeme öncesi belgeler ve yapılan ödemeler.
    /// İlk bilgi girildiğinde açılır; hakedişin kendisi onaydan sonra kilitli kaldığı için ayrı tutulur.
    /// </summary>
    public class OdemeTakibi : TenantAggregateRoot
    {
        public const int FaturaNoMaxLength = 30;
        public const int AciklamaMaxLength = 500;

        /// <summary>Vergi borcu yoktur yazısının geçerlilik süresi.</summary>
        public const int VergiBelgesiGecerlilikGun = 15;

        public Guid HakedisId { get; private set; }
        public string? FaturaNo { get; private set; }
        public DateOnly? FaturaTarihi { get; private set; }
        /// <summary>Kamuda ödeme emrinin (tahakkuk) düzenlendiği tarih.</summary>
        public DateOnly? TahakkukTarihi { get; private set; }

        private readonly List<OdemeBelgeKaydi> _belgeler = new();
        /// <summary>Teslim alınan belgeler. Fatura burada değil, FaturaTarihi alanında tutulur.</summary>
        public IReadOnlyCollection<OdemeBelgeKaydi> Belgeler => _belgeler;

        private readonly List<OdemeKaydi> _odemeler = new();
        public IReadOnlyCollection<OdemeKaydi> Odemeler => _odemeler.AsReadOnly();

        public decimal OdenenTutar => _odemeler.Sum(o => o.Tutar);

        private OdemeTakibi() { }

        public OdemeTakibi(Hakedis hakedis)
        {
            hakedis.OnayliOlmali();
            Id = Guid.NewGuid();
            HakedisId = hakedis.Id;
        }

        public void BelgeleriBelirle(string? faturaNo, DateOnly? faturaTarihi, DateOnly? tahakkukTarihi, IEnumerable<OdemeBelgeKaydi> belgeler)
        {
            var yeni = belgeler.ToList();
            if (yeni.Any(b => b.Belge == OdemeBelgesi.Fatura || !Enum.IsDefined(b.Belge)) || yeni.DistinctBy(b => b.Belge).Count() != yeni.Count)
                throw new DomainException("Belge listesi geçersiz.", DomainErrorCodes.GecersizDeger);
            FaturaNo = string.IsNullOrWhiteSpace(faturaNo) ? null : faturaNo.Trim();
            FaturaTarihi = faturaTarihi;
            TahakkukTarihi = tahakkukTarihi;
            _belgeler.Clear();
            _belgeler.AddRange(yeni);
        }

        public DateOnly? BelgeTarihi(OdemeBelgesi belge) =>
            belge == OdemeBelgesi.Fatura ? FaturaTarihi : _belgeler.FirstOrDefault(b => b.Belge == belge)?.Tarih;

        /// <summary>Verilen ödeme gününde eksik olan veya geçerliliği bitmiş belgeler.</summary>
        public IReadOnlyList<OdemeBelgesi> EksikBelgeler(IEnumerable<OdemeBelgesi> aranan, DateOnly odemeGunu) =>
            aranan.Where(b => BelgeTarihi(b) is not { } tarih || SuresiGecti(b, tarih, odemeGunu)).ToList();

        public static bool SuresiGecti(OdemeBelgesi belge, DateOnly tarih, DateOnly gun) =>
            belge == OdemeBelgesi.VergiBorcuYoktur && tarih.AddDays(VergiBelgesiGecerlilikGun) < gun;

        /// <param name="odenecek">Hakedişin ödenecek tutarı.</param>
        /// <param name="aranan">Sözleşmede ödeme için aranan belgeler.</param>
        public OdemeKaydi OdemeEkle(decimal odenecek, IEnumerable<OdemeBelgesi> aranan, DateOnly tarih, decimal tutar, string? aciklama)
        {
            if (tutar <= 0 || ParaHesabi.Yuvarla(tutar) != tutar)
                throw new DomainException("Ödeme tutarı sıfırdan büyük ve kuruş hassasiyetinde olmalıdır.", DomainErrorCodes.GecersizDeger);
            if (EksikBelgeler(aranan, tarih) is { Count: > 0 } eksik)
                throw new DomainException("Ödeme öncesi belgeler eksik: " + string.Join(", ", eksik), DomainErrorCodes.OdemeOnKosuluEksik);
            if (tutar > odenecek - OdenenTutar)
                throw new DomainException("Ödeme, kalan tutarı aşıyor.", DomainErrorCodes.OdemeKalaniAsiyor);

            var odeme = new OdemeKaydi(Id, _odemeler.Select(o => o.Sira).DefaultIfEmpty().Max() + 1, tarih, tutar, aciklama);
            _odemeler.Add(odeme);
            return odeme;
        }

        public void OdemeSil(Guid odemeId) =>
            _odemeler.Remove(_odemeler.FirstOrDefault(o => o.Id == odemeId)
                ?? throw new DomainException("Ödeme kaydı bulunamadı.", DomainErrorCodes.KayitBulunamadi));

        public static OdemeDurumu Durum(decimal odenecek, decimal odenen) =>
            odenecek <= 0 ? OdemeDurumu.OdemeYok
            : odenen <= 0 ? OdemeDurumu.Bekliyor
            : odenen < odenecek ? OdemeDurumu.KismiOdendi : OdemeDurumu.Odendi;
    }

    public class OdemeBelgeKaydi
    {
        public OdemeBelgesi Belge { get; private set; }
        public DateOnly Tarih { get; private set; }

        private OdemeBelgeKaydi() { }

        public OdemeBelgeKaydi(OdemeBelgesi belge, DateOnly tarih)
        {
            Belge = belge;
            Tarih = tarih;
        }
    }

    public class OdemeKaydi : Entity
    {
        public Guid OdemeTakibiId { get; private set; }
        public int Sira { get; private set; }
        public DateOnly Tarih { get; private set; }
        public decimal Tutar { get; private set; }
        public string? Aciklama { get; private set; }

        private OdemeKaydi() { }

        internal OdemeKaydi(Guid takipId, int sira, DateOnly tarih, decimal tutar, string? aciklama)
        {
            Id = Guid.NewGuid();
            OdemeTakibiId = takipId;
            Sira = sira;
            Tarih = tarih;
            Tutar = tutar;
            Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();
        }
    }
}
