namespace Modules.ProgressPayment.Domain.Enums
{
    public enum IsDegisikligiDurumu
    {
        Taslak = 1,
        /// <summary>Sözleşme miktarlarına uygulandı; değiştirilemez.</summary>
        Onaylandi = 2
    }

    /// <summary>Bir metraj satırının ölçüm kaynağı.</summary>
    public enum MetrajKaynagi
    {
        Elle = 1,
        Excel = 2,
        Ifc = 3
    }

    public enum EkDosyaTuru
    {
        /// <summary>Metrajın kanıtı: ataşman, kroki, saha fotoğrafı.</summary>
        Atasman = 1,
        /// <summary>Kesintinin kanıtı: tutanak, fatura, borç yazısı.</summary>
        Tutanak = 2,
        Diger = 99
    }
}
