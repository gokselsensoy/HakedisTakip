namespace Modules.ProgressPayment.Domain.Enums
{
    public enum HakedisDurumu
    {
        /// <summary>Miktarlar ve kesintiler girilebilir.</summary>
        Taslak = 1,

        /// <summary>Kontrol/onay bekliyor; düzenlenemez.</summary>
        Onayda = 2,

        /// <summary>Kesinleşmiş ve kilitlenmiştir; bir sonraki hakedişin "önceki" değerleri buradan gelir.</summary>
        Onaylandi = 3
    }
}
