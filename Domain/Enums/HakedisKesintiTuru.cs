namespace Domain.Enums
{
    /// <summary>
    /// Elle girilen kesintiler. Teminat, KDV ve tevkifat sözleşme oranlarından otomatik hesaplanır.
    /// </summary>
    public enum HakedisKesintiTuru
    {
        /// <summary>Gecikme, İSG ihlali vb. sözleşme cezaları.</summary>
        Ceza = 1,

        /// <summary>Ana yüklenicinin taşeron adına aldığı malzemenin bedeli.</summary>
        MalzemeMahsubu = 2,

        /// <summary>Verilen avansın hakedişten geri düşülmesi.</summary>
        AvansMahsubu = 3,

        /// <summary>Yemek, konaklama vb. taşeron adına yapılan giderler.</summary>
        GiderMahsubu = 4,

        Diger = 99
    }
}
