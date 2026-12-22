using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Hakedisler
{
    /// <summary>Hakedişe elle eklenen kesinti (ceza, malzeme mahsubu, avans mahsubu vb.).</summary>
    public class HakedisKesintisi : Entity
    {
        public Guid HakedisId { get; private set; }
        public HakedisKesintiTuru Tur { get; private set; }
        public string Aciklama { get; private set; } = null!;
        public decimal Tutar { get; private set; }

        private HakedisKesintisi() { }

        internal HakedisKesintisi(Guid hakedisId, HakedisKesintiTuru tur, string aciklama, decimal tutar)
        {
            if (string.IsNullOrWhiteSpace(aciklama))
                throw new DomainException("Kesinti açıklaması boş olamaz.", DomainErrorCodes.GecersizDeger);
            if (tutar <= 0)
                throw new DomainException("Kesinti tutarı sıfırdan büyük olmalıdır.", DomainErrorCodes.GecersizDeger);

            Id = Guid.NewGuid();
            HakedisId = hakedisId;
            Tur = tur;
            Aciklama = aciklama.Trim();
            Tutar = Math.Round(tutar, 2, MidpointRounding.AwayFromZero);
        }
    }
}
