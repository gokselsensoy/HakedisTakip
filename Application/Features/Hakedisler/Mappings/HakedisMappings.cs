using Application.Features.Hakedisler.DTOs;
using Domain.Entities.Hakedisler;

namespace Application.Features.Hakedisler.Mappings
{
    /// <summary>
    /// Hakediş tutarları domain'de hesaplanan özelliklerdir (veritabanında saklanmaz). Bu yüzden
    /// DTO'lar SQL projeksiyonu yerine yüklenmiş aggregate'ten üretilir; böylece ekrandaki her
    /// rakam domain'deki tek hesaplama kuralından gelir.
    /// </summary>
    public static class HakedisMappings
    {
        public static HakedisKalemiDto ToDto(this HakedisKalemi k) => new(
            k.Id,
            k.SozlesmeKalemiId,
            k.PozNo,
            k.Tanim,
            k.Birim,
            k.BirimFiyat,
            k.SozlesmeMiktari,
            k.OncekiKumulatifMiktar,
            k.BuDonemMiktari,
            k.KumulatifMiktar,
            k.OncekiTutar,
            k.BuDonemTutari,
            k.KumulatifTutar,
            k.GerceklesmeYuzdesi);

        public static HakedisKesintisiDto ToDto(this HakedisKesintisi k) => new(k.Id, k.Tur, k.Aciklama, k.Tutar);

        public static HakedisOzetiDto ToOzetDto(this Hakedis h) => new(
            h.KumulatifIsTutari,
            h.BuDonemIsTutari,
            h.KesintiOranlari.KdvOrani,
            h.KdvTutari,
            h.KesintiOranlari.KdvTevkifatOrani,
            h.KdvTevkifatTutari,
            h.KesintiOranlari.TeminatOrani,
            h.TeminatKesintisi,
            h.DigerKesintilerToplami,
            h.NetOdenecekTutar);

        public static HakedisDto ToDto(this Hakedis h) => new(
            h.Id,
            h.SozlesmeId,
            h.DonemNo,
            h.DonemBaslangic,
            h.DonemBitis,
            h.Durum,
            h.OnaylanmaTarihi,
            h.RedNotu,
            h.ToOzetDto(),
            h.Kalemler.OrderBy(k => k.PozNo).Select(k => k.ToDto()).ToList(),
            h.Kesintiler.Select(k => k.ToDto()).ToList());

        public static HakedisListeDto ToListeDto(this Hakedis h) => new(
            h.Id,
            h.SozlesmeId,
            h.DonemNo,
            h.DonemBaslangic,
            h.DonemBitis,
            h.Durum,
            h.BuDonemIsTutari,
            h.NetOdenecekTutar,
            h.OnaylanmaTarihi);
    }
}
