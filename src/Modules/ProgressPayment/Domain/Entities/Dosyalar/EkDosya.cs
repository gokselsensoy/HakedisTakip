using Modules.ProgressPayment.Domain.Enums;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Dosyalar
{
    /// <summary>Hakedişe eklenen kanıt dosyası. İçerik dosya deposunda, burada yalnız künyesi ve SHA-256 özeti durur.</summary>
    public class EkDosya : AuditableEntity, IAggregateRoot, ITenantEntity
    {
        public const int AdMaxLength = 200;

        public Guid TenantId { get; private set; }
        public Guid HakedisId { get; private set; }
        /// <summary>Ataşmanın kanıtladığı kalem (opsiyonel).</summary>
        public Guid? HakedisKalemiId { get; private set; }
        /// <summary>Tutanağın dayanağı olduğu kesinti (opsiyonel).</summary>
        public Guid? KesintiId { get; private set; }
        public EkDosyaTuru Tur { get; private set; }
        public string Ad { get; private set; } = null!;
        public string IcerikTuru { get; private set; } = null!;
        public long Boyut { get; private set; }
        public string DepoAnahtari { get; private set; } = null!;
        public string Sha256 { get; private set; } = null!;

        private EkDosya() { }

        public EkDosya(string depoAnahtari, Guid hakedisId, Guid? hakedisKalemiId, Guid? kesintiId, EkDosyaTuru tur, string ad, string icerikTuru, long boyut, string sha256)
        {
            Id = Guid.NewGuid();
            DepoAnahtari = depoAnahtari;
            HakedisId = hakedisId;
            HakedisKalemiId = hakedisKalemiId;
            KesintiId = kesintiId;
            Tur = tur;
            Ad = ad;
            IcerikTuru = icerikTuru;
            Boyut = boyut;
            Sha256 = sha256;
        }
    }
}
