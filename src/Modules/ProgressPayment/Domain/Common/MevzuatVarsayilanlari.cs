namespace Modules.ProgressPayment.Domain.Common
{
    /// <summary>
    /// Yeni sözleşme formlarında önerilen varsayılan değerler. Hesap motoru bu sabitleri doğrudan KULLANMAZ;
    /// her oran sözleşmenin <see cref="ValueObjects.HesapProfili"/>'nde saklanır ve hakedişe kopyalanır.
    /// Böylece mevzuat değiştiğinde eski hakedişler değişmez.
    ///
    /// Kaynaklar ve doğrulama durumu: docs/hesap-kurallari.md. Değerler ikincil kaynaklara dayanır;
    /// canlı kullanımdan önce SMMM/YMM teyidi gerekir.
    /// </summary>
    public static class MevzuatVarsayilanlari
    {
        /// <summary>Genel KDV oranı.</summary>
        public const decimal KdvOrani = 0.20m;

        /// <summary>Yapım işlerinde KDV tevkifatı 4/10 (KDV Genel Uygulama Tebliği I/C-2.1.3.2.1).</summary>
        public const decimal YapimIsiTevkifatOrani = 0.40m;

        /// <summary>e-Fatura tevkifat kodu: yapım işleri ile bu işlerle birlikte ifa edilen mühendislik-mimarlık ve etüt-proje hizmetleri.</summary>
        public const string YapimIsiTevkifatKodu = "601";

        /// <summary>Belirlenmiş alıcı olmayan KDV mükelleflerinde tevkifat için KDV dahil sözleşme bedeli eşiği.</summary>
        public const decimal TevkifatEsigiKdvDahil = 5_000_000m;

        /// <summary>Yıllara yaygın inşaat ve onarım işlerinde gelir/kurumlar vergisi stopajı (GVK 94/3).</summary>
        public const decimal YillaraYayginStopajOrani = 0.05m;

        /// <summary>Raylı sistem, gemi, nükleer santral vb. işlerde indirimli stopaj.</summary>
        public const decimal IndirimliStopajOrani = 0.01m;

        /// <summary>Kamu hakedişlerinde damga vergisi: binde 9,48.</summary>
        public const decimal KamuDamgaVergisiOrani = 0.00948m;

        /// <summary>Kamu ara hakedişlerinden kesilen teminat oranı.</summary>
        public const decimal KamuTeminatOrani = 0.03m;

        /// <summary>Özel sektörde yaygın teminat (retention) oranı; sözleşmeye göre %5–10.</summary>
        public const decimal OzelTeminatOrani = 0.05m;

        /// <summary>Avans mahsup oranı = avans oranı × bu katsayı (%20 avans → %30 mahsup).</summary>
        public const decimal AvansMahsupKatsayisi = 1.5m;

        /// <summary>Kamuda fiyat farkı tutarından kesilen ek kesin teminat.</summary>
        public const decimal KamuFiyatFarkiTeminatOrani = 0.06m;

        /// <summary>Birim fiyatlı kamu işinde sözleşme bedeline göre iş artışı sınırı (anahtar teslimde %10).</summary>
        public const decimal KamuIsArtisiLimitOrani = 0.20m;

        /// <summary>Fiyat farkı formülündeki sabit katsayı B (Esaslar md. 5/2-c).</summary>
        public const decimal FiyatFarkiBKatsayisi = 0.90m;

        /// <summary>Kamu ödemelerinde SGK borcu sorgusu sınırı (15.11.2026 sonrası ilanlar).</summary>
        public const decimal KamuSgkBorcSiniri = 50_000m;

        /// <summary>Kamu ödemelerinde vergi borcu sorgusu eşiği.</summary>
        public const decimal KamuVergiBorcEsigi = 5_000m;
    }
}
