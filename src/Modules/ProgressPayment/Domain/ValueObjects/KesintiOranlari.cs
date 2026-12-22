using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.ValueObjects
{
    /// <summary>
    /// Sözleşmede belirlenen ve her hakedişe otomatik uygulanan oranlar.
    /// Oranlar ondalık olarak tutulur: %5 => 0.05
    /// </summary>
    public class KesintiOranlari : ValueObject
    {
        /// <summary>Brüt iş tutarından tutulan teminat (iş sonunda iade edilir). Örn: 0.05</summary>
        public decimal TeminatOrani { get; private set; }

        /// <summary>Brüt iş tutarı üzerine eklenen KDV. Örn: 0.20</summary>
        public decimal KdvOrani { get; private set; }

        /// <summary>KDV'nin alıcı tarafından tevkif edilen (kesilen) kısmı. Örn: 4/10 => 0.40</summary>
        public decimal KdvTevkifatOrani { get; private set; }

        private KesintiOranlari() { } // EF Core

        public KesintiOranlari(decimal teminatOrani, decimal kdvOrani, decimal kdvTevkifatOrani)
        {
            OranKontrol(teminatOrani, nameof(TeminatOrani));
            OranKontrol(kdvOrani, nameof(KdvOrani));
            OranKontrol(kdvTevkifatOrani, nameof(KdvTevkifatOrani));

            TeminatOrani = teminatOrani;
            KdvOrani = kdvOrani;
            KdvTevkifatOrani = kdvTevkifatOrani;
        }

        private static void OranKontrol(decimal oran, string ad)
        {
            if (oran < 0 || oran > 1)
                throw new DomainException($"{ad} 0 ile 1 arasında olmalıdır.", DomainErrorCodes.GecersizDeger);
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return TeminatOrani;
            yield return KdvOrani;
            yield return KdvTevkifatOrani;
        }
    }
}
