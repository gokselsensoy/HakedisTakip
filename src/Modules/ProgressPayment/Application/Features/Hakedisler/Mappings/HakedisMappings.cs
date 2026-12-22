using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Hesaplama;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Mappings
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

        public static HakedisIcmaliDto ToDto(this HakedisIcmali i) => new(
            i.KumulatifIsTutari,
            i.OncekiIsTutari,
            i.BuDonemIsTutari,
            i.KdvTutari,
            i.TahakkukTutari,
            i.TevkifatUygulandi,
            i.TevkifEdilenKdv,
            i.StopajTutari,
            i.DamgaVergisi,
            i.TeminatKesintisi,
            i.AvansMahsubu,
            i.AvansKalanBakiye,
            i.GecikmeCezasi,
            i.ToplamKesinti,
            i.NetOdenecekTutar,
            i.Satirlar.Select(x => new IcmalSatiriDto(x.Kod, x.Aciklama, x.Tutar, x.Tur)).ToList(),
            i.Uyarilar.ToList());

        public static HakedisDto ToDto(this Hakedis h) => new(
            h.Id,
            h.SozlesmeId,
            h.DonemNo,
            h.DonemBaslangic,
            h.DonemBitis,
            h.Durum,
            h.OnaylanmaTarihi,
            h.RedNotu,
            h.OncekiGecikmeGunu,
            h.GecikmeGunu,
            h.HesapProfili.ToDto(),
            h.Icmal.ToDto(),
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
