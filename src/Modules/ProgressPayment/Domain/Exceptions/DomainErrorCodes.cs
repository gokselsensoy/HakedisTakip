namespace Modules.ProgressPayment.Domain.Exceptions
{
    /// <summary>
    /// Domain kurallarına özel, dilden bağımsız hata kodları.
    /// Kullanıcıya gösterilecek metin WebApi/Resources/SharedResource*.resx içinde çözülür.
    /// </summary>
    public static class DomainErrorCodes
    {
        // Sözleşme
        public const string SozlesmeTaslakDegil = "SOZLESME_TASLAK_DEGIL";
        public const string SozlesmeAktifDegil = "SOZLESME_AKTIF_DEGIL";
        public const string SozlesmeKalemiYok = "SOZLESME_KALEMI_YOK";
        public const string PozNoTekrar = "POZ_NO_TEKRAR";

        // Hakediş
        public const string HakedisDuzenlenemez = "HAKEDIS_DUZENLENEMEZ";
        public const string HakedisDurumGecersiz = "HAKEDIS_DURUM_GECERSIZ";
        public const string OncekiHakedisOnaylanmamis = "ONCEKI_HAKEDIS_ONAYLANMAMIS";
        public const string HakedisDonemGecersiz = "HAKEDIS_DONEM_GECERSIZ";
        public const string SozlesmeMiktariAsildi = "SOZLESME_MIKTARI_ASILDI";
        public const string HakedisBos = "HAKEDIS_BOS";
        public const string AvansMahsubuOtomatik = "AVANS_MAHSUBU_OTOMATIK";
        public const string GecikmeCezasiTanimsiz = "GECIKME_CEZASI_TANIMSIZ";

        // Genel
        public const string GecersizDeger = "GECERSIZ_DEGER";
        public const string KayitBulunamadi = "KAYIT_BULUNAMADI";
    }
}
