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

        public const string OnayYetkisiYok = "ONAY_YETKISI_YOK";
        public const string EkDosyaSiniri = "EK_DOSYA_SINIRI";
        public const string MetrajliKalem = "METRAJLI_KALEM";
        public const string MetrajSatiriGecersiz = "METRAJ_SATIRI_GECERSIZ";

        // Fiyat farkı ve iş değişikliği
        public const string FiyatFarkiKatsayiToplami = "FIYAT_FARKI_KATSAYI_TOPLAMI";
        public const string IsArtisiLimiti = "IS_ARTISI_LIMITI";
        public const string IsDegisikligiKilitli = "IS_DEGISIKLIGI_KILITLI";
        public const string IsDegisikligiBos = "IS_DEGISIKLIGI_BOS";
        public const string YeniPozFiyatiYok = "YENI_POZ_FIYATI_YOK";
        public const string PozFiyatiUyusmuyor = "POZ_FIYATI_UYUSMUYOR";
        public const string EksilisYapilanIsiAsiyor = "EKSILIS_YAPILAN_ISI_ASIYOR";

        // Kapanış ve ödeme
        public const string SozlesmeKapandi = "SOZLESME_KAPANDI";
        public const string KesinHakedisKosuluEksik = "KESIN_HAKEDIS_KOSULU_EKSIK";
        public const string KesinHakedisFiyatFarkiEksik = "KESIN_HAKEDIS_FIYAT_FARKI_EKSIK";
        public const string KabulTarihleriGecersiz = "KABUL_TARIHLERI_GECERSIZ";
        public const string KabulTarihiKullanildi = "KABUL_TARIHI_KULLANILDI";
        public const string TeminatIadesiFazla = "TEMINAT_IADESI_FAZLA";
        public const string OdemeOnKosuluEksik = "ODEME_ON_KOSULU_EKSIK";
        public const string OdemeKalaniAsiyor = "ODEME_KALANI_ASIYOR";

        // Genel
        public const string GecersizDeger = "GECERSIZ_DEGER";
        public const string KayitBulunamadi = "KAYIT_BULUNAMADI";
    }
}
