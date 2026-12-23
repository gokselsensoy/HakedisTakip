namespace Modules.ProgressPayment.Domain.Enums
{
    /// <summary>Fiyat farkı formülündeki girdi grupları (Esaslar md. 5/2).</summary>
    public enum GirdiGrubu
    {
        /// <summary>a — işçilik (İ).</summary>
        Iscilik = 1,
        /// <summary>b1 — metalik olmayan mineral ürünler (Ç).</summary>
        Mineral = 2,
        /// <summary>b2 — demir ve çelik (D).</summary>
        DemirCelik = 3,
        /// <summary>b3 — akaryakıt (AY).</summary>
        Akaryakit = 4,
        /// <summary>b4 — diğer katı ve sıvı yakıtlar (Y).</summary>
        DigerYakit = 5,
        /// <summary>b5 — ağaç ve mantar ürünleri (K).</summary>
        Ahsap = 6,
        /// <summary>b6 — diğer malzemeler (G).</summary>
        DigerMalzeme = 7,
        /// <summary>c — makine ve ekipman amortismanı (M).</summary>
        Makine = 8
    }

    public enum FiyatFarkiSatirTuru
    {
        /// <summary>Uygulama ayının endeksleriyle hesaplandı.</summary>
        Kesin = 1,

        /// <summary>Aynı ayda birden çok hakediş var ve endeks yok: önceki ayın endeksiyle hesaplandı, sonra düzeltilir (md. 6/2).</summary>
        Gecici = 2,

        /// <summary>Önceki bir hakedişin, endeksler yayımlandıktan sonra hesaplanan farkı.</summary>
        SonradanHesaplanan = 3,

        /// <summary>Önceki bir hakedişte geçici ödenen farkın geri alınması.</summary>
        GeciciMahsubu = 4
    }
}
