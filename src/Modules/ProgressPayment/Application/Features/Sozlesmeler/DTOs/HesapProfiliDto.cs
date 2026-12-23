using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs
{
    /// <summary>Sözleşmenin hakediş hesap kuralları. Oranlar ondalık: %5 => 0.05. Ayrıntı: docs/hesap-kurallari.md</summary>
    public record HesapProfiliDto(
        HesapModu Mod,
        decimal KdvOrani,
        AliciTuru AliciTuru,
        decimal KdvTevkifatOrani,
        string? TevkifatKodu,
        decimal TevkifatEsigiKdvDahil,
        decimal StopajOrani,
        decimal DamgaVergisiOrani,
        decimal TeminatOrani,
        decimal AvansTutari,
        decimal AvansMahsupKatsayisi,
        decimal GunlukGecikmeCezasiOrani,
        decimal GecikmeCezasiTavanOrani,
        decimal FiyatFarkiTeminatOrani = 0,
        decimal IsArtisiLimitOrani = 0);

    public static class HesapProfiliMappings
    {
        public static HesapProfiliDto ToDto(this HesapProfili p) => new(
            p.Mod, p.KdvOrani, p.AliciTuru, p.KdvTevkifatOrani, p.TevkifatKodu, p.TevkifatEsigiKdvDahil,
            p.StopajOrani, p.DamgaVergisiOrani, p.TeminatOrani, p.AvansTutari, p.AvansMahsupKatsayisi,
            p.GunlukGecikmeCezasiOrani, p.GecikmeCezasiTavanOrani, p.FiyatFarkiTeminatOrani, p.IsArtisiLimitOrani);

        public static HesapProfili ToDomain(this HesapProfiliDto d) => new(
            d.Mod, d.KdvOrani, d.AliciTuru, d.KdvTevkifatOrani, d.TevkifatKodu, d.TevkifatEsigiKdvDahil,
            d.StopajOrani, d.DamgaVergisiOrani, d.TeminatOrani, d.AvansTutari, d.AvansMahsupKatsayisi,
            d.GunlukGecikmeCezasiOrani, d.GecikmeCezasiTavanOrani, d.FiyatFarkiTeminatOrani, d.IsArtisiLimitOrani);
    }
}
