using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Endeksler
{
    /// <summary>
    /// Bir endeksin (TÜFE, Yİ-ÜFE alt endeksi, akaryakıt fiyatı) bir aydaki değeri. TÜİK/EPDK yayınından elle ya da
    /// dosyayla girilir. Hakedişe hesaplanan Pn kopyalandığı için değer sonradan düzeltilse de onaylı hakediş değişmez.
    /// </summary>
    public class EndeksDegeri : AuditableEntity, IAggregateRoot, ITenantEntity
    {
        public const int KodMaxLength = 40;

        public Guid TenantId { get; private set; }
        public string Kod { get; private set; } = null!;
        public DateOnly Ay { get; private set; }
        public decimal Deger { get; private set; }

        private EndeksDegeri() { }

        public EndeksDegeri(string kod, DateOnly ay, decimal deger)
        {
            if (string.IsNullOrWhiteSpace(kod) || kod.Trim().Length > KodMaxLength)
                throw new DomainException("Endeks kodu geçersiz.", DomainErrorCodes.GecersizDeger);
            Id = Guid.NewGuid();
            Kod = kod.Trim().ToUpperInvariant();
            Ay = new DateOnly(ay.Year, ay.Month, 1);
            DegerBelirle(deger);
        }

        public void DegerBelirle(decimal deger)
        {
            if (deger <= 0) throw new DomainException("Endeks değeri sıfırdan büyük olmalıdır.", DomainErrorCodes.GecersizDeger);
            Deger = deger;
        }
    }
}
