namespace Modules.ProgressPayment.Domain.Enums
{
    /// <summary>Hakedişin sırayla geçtiği onay aşamaları. Hangilerinin kullanılacağı sözleşmede seçilir.</summary>
    public enum OnayAsamasi
    {
        Saha = 1,
        TeknikOfis = 2,
        ProjeMuduru = 3,
        Finans = 4
    }

    public enum OnayIslemi
    {
        OnayaGonderildi = 1,
        Onaylandi = 2,
        Reddedildi = 3
    }
}
