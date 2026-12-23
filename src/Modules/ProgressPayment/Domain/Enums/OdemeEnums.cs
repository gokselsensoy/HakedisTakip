namespace Modules.ProgressPayment.Domain.Enums
{
    /// <summary>Hakedişten kesilen ve iş bitince iade edilen teminatlar.</summary>
    public enum TeminatTuru
    {
        /// <summary>Hakediş iş tutarından kesilen teminat (özelde genelde %5–10, kamuda %3 ara hakediş kesintisi).</summary>
        Hakedis = 1,

        /// <summary>Fiyat farkından kesilen ek teminat (kamu %6).</summary>
        FiyatFarki = 2
    }

    /// <summary>Ödemeden önce görülmesi gereken belgeler. Hangilerinin arandığı sözleşmede seçilir.</summary>
    public enum OdemeBelgesi
    {
        Fatura = 1,
        /// <summary>SGK borcu yoktur yazısı.</summary>
        SgkBorcuYoktur = 2,
        /// <summary>Vergi borcu yoktur yazısı; alındığı tarihten itibaren 15 gün geçerli sayılır.</summary>
        VergiBorcuYoktur = 3,
        /// <summary>Dönemin SGK hizmet bildirgesi (asıl işverenin müteselsil sorumluluğu için).</summary>
        SgkBildirgesi = 4,
        /// <summary>İşçi ücretlerinin ödendiğini gösteren bordro ve banka dekontu.</summary>
        UcretBordrosu = 5
    }

    public enum OdemeDurumu
    {
        Bekliyor = 1,
        KismiOdendi = 2,
        Odendi = 3,
        /// <summary>Ödenecek tutar sıfır veya eksi: kesintiler tahakkuku aşıyor.</summary>
        OdemeYok = 4
    }
}
