using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Hakedisler
{
    /// <summary>Onay zincirindeki bir işlem. Yalnız eklenir.</summary>
    public class HakedisOnayKaydi : Entity
    {
        public Guid HakedisId { get; private set; }
        public int Sira { get; private set; }
        public OnayIslemi Islem { get; private set; }
        public OnayAsamasi? Asama { get; private set; }
        public Guid? KullaniciId { get; private set; }
        public string KullaniciAdi { get; private set; } = null!;
        public DateTime Tarih { get; private set; }
        public string? Not { get; private set; }

        private HakedisOnayKaydi() { }

        internal HakedisOnayKaydi(Guid hakedisId, int sira, OnayIslemi islem, OnayAsamasi? asama, Onaylayan kim, string? not)
        {
            Id = Guid.NewGuid();
            HakedisId = hakedisId;
            Sira = sira;
            Islem = islem;
            Asama = asama;
            KullaniciId = kim.Id;
            KullaniciAdi = kim.Ad;
            Tarih = DateTime.UtcNow;
            Not = not;
        }
    }

    /// <summary>İşlemi yapan kişi ve onaylayabildiği aşamalar.</summary>
    public record Onaylayan(Guid? Id, string Ad, IReadOnlyCollection<OnayAsamasi> Asamalar)
    {
        /// <summary>Kullanıcısı olmayan işlem (demo verisi, arka plan işi).</summary>
        public static readonly Onaylayan Sistem = new(null, "Sistem", Enum.GetValues<OnayAsamasi>());
    }

    /// <summary>Hesaplandığı anda hakedişe kopyalanan fiyat farkı satırı.</summary>
    public class HakedisFiyatFarki : Entity
    {
        public Guid HakedisId { get; private set; }
        public FiyatFarkiSatirTuru Tur { get; private set; }
        /// <summary>Farkın ait olduğu hakediş; sonradan hesaplananlarda önceki bir dönem.</summary>
        public int KaynakDonemNo { get; private set; }
        public DateOnly PlanAyi { get; private set; }
        public DateOnly EndeksAyi { get; private set; }
        public decimal IsTutari { get; private set; }
        public decimal DusulenAvans { get; private set; }
        public decimal Pn { get; private set; }
        public decimal Tutar { get; private set; }

        private HakedisFiyatFarki() { }

        internal HakedisFiyatFarki(Guid hakedisId, FiyatFarkiSatirTuru tur, int kaynakDonemNo, FiyatFarkiDilimi d)
        {
            Id = Guid.NewGuid();
            HakedisId = hakedisId;
            Tur = tur;
            KaynakDonemNo = kaynakDonemNo;
            (PlanAyi, EndeksAyi, IsTutari, DusulenAvans, Pn, Tutar) = d;
        }
    }

    public record FiyatFarkiSatiri(FiyatFarkiSatirTuru Tur, int KaynakDonemNo, FiyatFarkiDilimi Dilim);

    public record MetrajGirdisi(
        string Aciklama, decimal Adet, decimal? En, decimal? Boy, decimal? Yukseklik, bool Minha, MetrajKaynagi Kaynak, string? KaynakRef);

    /// <summary>
    /// Metraj cetveli satırı: bir kalemin bu dönemki miktarının bir parçası.
    /// Miktar = adet × girilen boyutlar; minha (boşluk) satırı eksi yazılır.
    /// </summary>
    public class MetrajSatiri : Entity
    {
        public Guid HakedisId { get; private set; }
        public Guid HakedisKalemiId { get; private set; }
        public int Sira { get; private set; }
        public string Aciklama { get; private set; } = null!;
        public decimal Adet { get; private set; }
        public decimal? En { get; private set; }
        public decimal? Boy { get; private set; }
        public decimal? Yukseklik { get; private set; }
        public bool Minha { get; private set; }
        public MetrajKaynagi Kaynak { get; private set; }
        public string? KaynakRef { get; private set; }

        public decimal Miktar =>
            Math.Round(Adet * (En ?? 1) * (Boy ?? 1) * (Yukseklik ?? 1), 3, MidpointRounding.AwayFromZero) * (Minha ? -1 : 1);

        private MetrajSatiri() { }

        internal MetrajSatiri(Guid hakedisId, Guid hakedisKalemiId, int sira, MetrajGirdisi g)
        {
            if (string.IsNullOrWhiteSpace(g.Aciklama) || g.Adet <= 0 || g.En <= 0 || g.Boy <= 0 || g.Yukseklik <= 0)
                throw new DomainException("Metraj satırında açıklama boş, adet ve boyutlar sıfır veya eksi olamaz.", DomainErrorCodes.MetrajSatiriGecersiz);
            Id = Guid.NewGuid();
            HakedisId = hakedisId;
            HakedisKalemiId = hakedisKalemiId;
            Sira = sira;
            Aciklama = g.Aciklama.Trim();
            (Adet, En, Boy, Yukseklik) = (g.Adet, g.En, g.Boy, g.Yukseklik);
            Minha = g.Minha;
            Kaynak = g.Kaynak;
            KaynakRef = g.KaynakRef;
        }
    }
}
