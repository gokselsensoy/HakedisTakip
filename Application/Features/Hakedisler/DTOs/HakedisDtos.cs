using Domain.Enums;

namespace Application.Features.Hakedisler.DTOs
{
    public record HakedisKalemiDto(
        Guid Id,
        Guid SozlesmeKalemiId,
        string PozNo,
        string Tanim,
        string Birim,
        decimal BirimFiyat,
        decimal SozlesmeMiktari,
        decimal OncekiKumulatifMiktar,
        decimal BuDonemMiktari,
        decimal KumulatifMiktar,
        decimal OncekiTutar,
        decimal BuDonemTutari,
        decimal KumulatifTutar,
        decimal GerceklesmeYuzdesi);

    public record HakedisKesintisiDto(Guid Id, HakedisKesintiTuru Tur, string Aciklama, decimal Tutar);

    /// <summary>Hakediş icmali (özet sayfası).</summary>
    public record HakedisOzetiDto(
        decimal KumulatifIsTutari,
        decimal BuDonemIsTutari,
        decimal KdvOrani,
        decimal KdvTutari,
        decimal KdvTevkifatOrani,
        decimal KdvTevkifatTutari,
        decimal TeminatOrani,
        decimal TeminatKesintisi,
        decimal DigerKesintilerToplami,
        decimal NetOdenecekTutar);

    public record HakedisDto(
        Guid Id,
        Guid SozlesmeId,
        int DonemNo,
        DateOnly DonemBaslangic,
        DateOnly DonemBitis,
        HakedisDurumu Durum,
        DateTime? OnaylanmaTarihi,
        string? RedNotu,
        HakedisOzetiDto Ozet,
        List<HakedisKalemiDto> Kalemler,
        List<HakedisKesintisiDto> Kesintiler);

    public record HakedisListeDto(
        Guid Id,
        Guid SozlesmeId,
        int DonemNo,
        DateOnly DonemBaslangic,
        DateOnly DonemBitis,
        HakedisDurumu Durum,
        decimal BuDonemIsTutari,
        decimal NetOdenecekTutar,
        DateTime? OnaylanmaTarihi);
}
