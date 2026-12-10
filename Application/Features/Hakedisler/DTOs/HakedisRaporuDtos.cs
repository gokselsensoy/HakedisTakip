namespace Application.Features.Hakedisler.DTOs
{
    public enum RaporFormati
    {
        Excel = 1,
        Pdf = 2
    }

    /// <summary>
    /// Hakediş raporunu üretmek için gereken her şey: hakedişin kendisi + rapor başlığında
    /// görünen proje, taşeron ve sözleşme bilgileri.
    /// </summary>
    public record HakedisRaporVerisiDto(
        HakedisDto Hakedis,
        string ProjeKodu,
        string ProjeAdi,
        string? ProjeKonumu,
        string TaseronUnvani,
        string TaseronVergiNo,
        string SozlesmeNo,
        string SozlesmeKonusu,
        DateOnly SozlesmeTarihi,
        decimal SozlesmeBedeli)
    {
        /// <summary>Önceki hakedişlerde ödenmiş (kümülatif) iş tutarı.</summary>
        public decimal OncekiIsTutari => Hakedis.Ozet.KumulatifIsTutari - Hakedis.Ozet.BuDonemIsTutari;

        /// <summary>Sözleşme bedelinin yüzde kaçının gerçekleştiği (fiziki değil, parasal ilerleme).</summary>
        public decimal ParasalGerceklesmeYuzdesi =>
            SozlesmeBedeli == 0 ? 0 : Math.Round(Hakedis.Ozet.KumulatifIsTutari / SozlesmeBedeli * 100, 2);
    }

    public record RaporDosyasi(byte[] Icerik, string IcerikTuru, string DosyaAdi);
}
