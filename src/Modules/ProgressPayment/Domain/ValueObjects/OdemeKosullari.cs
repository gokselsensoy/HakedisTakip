using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;

namespace Modules.ProgressPayment.Domain.ValueObjects
{
    /// <summary>Sözleşmenin ödeme vadesi, teminat iadesi ve ödeme öncesi belge hükümleri. Kaynaklar: docs/hesap-kurallari.md, kural 11–13.</summary>
    public class OdemeKosullari
    {
        public const int OzelVadeGun = 30;
        public const int KamuVadeGun = 15;
        public const decimal VarsayilanGeciciKabulIadeOrani = 0.50m;

        /// <summary>Özel: faturadan itibaren gün. Kamu: tahakkuktan itibaren gün.</summary>
        public int VadeGun { get; private set; }

        /// <summary>Teminatın geçici kabulde iade edilen kısmı; kalanı kesin kabulde iade edilir.</summary>
        public decimal GeciciKabulIadeOrani { get; private set; }

        /// <summary>Eksikse ödeme kaydedilemeyen belgeler.</summary>
        public IReadOnlyList<OdemeBelgesi> Belgeler { get; private set; } = [];

        private OdemeKosullari() { } // EF Core

        public OdemeKosullari(int vadeGun, decimal geciciKabulIadeOrani, IEnumerable<OdemeBelgesi> belgeler)
        {
            if (vadeGun is < 1 or > 365)
                throw new DomainException("Vade 1 ile 365 gün arasında olmalıdır.", DomainErrorCodes.GecersizDeger);
            if (geciciKabulIadeOrani is < 0 or > 1)
                throw new DomainException("Geçici kabulde iade oranı 0 ile 1 arasında olmalıdır.", DomainErrorCodes.GecersizDeger);
            VadeGun = vadeGun;
            GeciciKabulIadeOrani = geciciKabulIadeOrani;
            Belgeler = belgeler.Distinct().Order().ToList();
            if (!Belgeler.All(Enum.IsDefined))
                throw new DomainException("Ödeme belgesi geçersiz.", DomainErrorCodes.GecersizDeger);
        }

        public static OdemeKosullari Varsayilan(HesapModu mod) => mod == HesapModu.Kamu
            ? new(KamuVadeGun, VarsayilanGeciciKabulIadeOrani, [OdemeBelgesi.Fatura, OdemeBelgesi.SgkBorcuYoktur, OdemeBelgesi.VergiBorcuYoktur])
            : new(OzelVadeGun, VarsayilanGeciciKabulIadeOrani, [OdemeBelgesi.Fatura, OdemeBelgesi.SgkBildirgesi, OdemeBelgesi.UcretBordrosu]);
    }

    /// <summary>İşin kapanış adımlarının tarihleri; gerçekleşmeyen adım null.</summary>
    /// <param name="KesinHesapOnay">Kesin hesabın (son metraj ve hesap) onaylandığı tarih.</param>
    /// <param name="SgkIlisiksizlik">SGK ilişiksizlik belgesinin tarihi.</param>
    public record KabulTarihleri(DateOnly? GeciciKabul, DateOnly? KesinHesapOnay, DateOnly? SgkIlisiksizlik, DateOnly? KesinKabul);
}
