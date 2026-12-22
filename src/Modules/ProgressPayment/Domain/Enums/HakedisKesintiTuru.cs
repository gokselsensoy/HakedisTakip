namespace Modules.ProgressPayment.Domain.Enums
{
    /// <summary>
    /// Elle girilen kesintiler. Stopaj, damga, tevkifat, teminat, avans mahsubu ve gecikme cezası
    /// sözleşmenin hesap profilinden otomatik hesaplanır (bkz. Hesaplama.HakedisHesaplayici).
    /// </summary>
    public enum HakedisKesintiTuru
    {
        /// <summary>İSG ihlali vb. sözleşme cezaları. Gecikme cezası profilde tanımlıysa otomatik hesaplanır.</summary>
        Ceza = 1,

        /// <summary>Ana yüklenicinin taşeron adına aldığı malzemenin bedeli.</summary>
        MalzemeMahsubu = 2,

        /// <summary>Verilen avansın elle düşülmesi. Profilde avans tutarı varsa mahsup otomatiktir ve bu tür kullanılamaz.</summary>
        AvansMahsubu = 3,

        /// <summary>Yemek, konaklama vb. taşeron adına yapılan giderler.</summary>
        GiderMahsubu = 4,

        /// <summary>SGK prim borcu mahsubu (kamuda borç sorgusu sonucu; özelde müteselsil sorumluluk güvencesi).</summary>
        SgkBorcuMahsubu = 5,

        /// <summary>Vergi dairesine olan borcun hakedişten mahsubu.</summary>
        VergiBorcuMahsubu = 6,

        Diger = 99
    }
}
