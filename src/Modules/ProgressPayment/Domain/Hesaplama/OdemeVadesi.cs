using Modules.ProgressPayment.Domain.Enums;

namespace Modules.ProgressPayment.Domain.Hesaplama
{
    /// <param name="SonGun">Son ödeme günü; henüz belli değilse null.</param>
    /// <param name="Aciklama">Günün nasıl bulunduğu veya neyin beklendiği.</param>
    public record VadeSonucu(DateOnly? SonGun, string Aciklama);

    /// <summary>Hakediş onayından son ödeme gününü bulur. Kurallar: docs/hesap-kurallari.md, kural 12.</summary>
    public static class OdemeVadesi
    {
        /// <summary>Kamuda onaylanan hakedişin tahakkuka bağlanması için tanınan süre.</summary>
        public const int KamuTahakkukGun = 30;

        public static VadeSonucu Hesapla(HesapModu mod, int vadeGun, DateOnly onay, DateOnly? fatura, DateOnly? tahakkuk)
        {
            if (mod == HesapModu.Kamu)
                return tahakkuk is { } t
                    ? new(t.AddDays(vadeGun), $"Tahakkuktan sonra {vadeGun} gün.")
                    : new(onay.AddDays(KamuTahakkukGun + vadeGun), $"Onaydan sonra en geç {KamuTahakkukGun} gün içinde tahakkuk, ardından {vadeGun} gün.");

            if (fatura is not { } f) return new(null, $"Fatura bekleniyor; vade faturadan sonra {vadeGun} gün.");
            return f < onay
                ? new(onay.AddDays(vadeGun), $"Fatura onaydan önce kesildiği için onaydan sonra {vadeGun} gün.")
                : new(f.AddDays(vadeGun), $"Faturadan sonra {vadeGun} gün.");
        }
    }
}
