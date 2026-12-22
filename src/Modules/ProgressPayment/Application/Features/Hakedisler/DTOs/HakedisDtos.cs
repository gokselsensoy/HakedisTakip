using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Hesaplama;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.DTOs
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

    public record IcmalSatiriDto(string Kod, string Aciklama, decimal Tutar, IcmalSatirTuru Tur);

    /// <summary>Hakediş icmali. Satırlar ekranda ve raporlarda aynen, bu sırayla gösterilir.</summary>
    public record HakedisIcmaliDto(
        decimal KumulatifIsTutari,
        decimal OncekiIsTutari,
        decimal BuDonemIsTutari,
        decimal KdvTutari,
        decimal TahakkukTutari,
        bool TevkifatUygulandi,
        decimal TevkifEdilenKdv,
        decimal StopajTutari,
        decimal DamgaVergisi,
        decimal TeminatKesintisi,
        decimal AvansMahsubu,
        decimal AvansKalanBakiye,
        decimal GecikmeCezasi,
        decimal ToplamKesinti,
        decimal NetOdenecekTutar,
        List<IcmalSatiriDto> Satirlar,
        List<string> Uyarilar);

    public record HakedisDto(
        Guid Id,
        Guid SozlesmeId,
        int DonemNo,
        DateOnly DonemBaslangic,
        DateOnly DonemBitis,
        HakedisDurumu Durum,
        DateTime? OnaylanmaTarihi,
        string? RedNotu,
        int OncekiGecikmeGunu,
        int GecikmeGunu,
        HesapProfiliDto Profil,
        HakedisIcmaliDto Icmal,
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
