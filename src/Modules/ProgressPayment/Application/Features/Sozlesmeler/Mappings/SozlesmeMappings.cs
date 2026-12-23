using Modules.ProgressPayment.Domain.ValueObjects;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Mappings
{
    public static class SozlesmeMappings
    {
        public static SozlesmeKalemiDto ToDto(this SozlesmeKalemi k) =>
            new(k.Id, k.PozNo, k.Tanim, k.Birim, k.Miktar, k.BirimFiyat, k.Tutar, k.IlkMiktar);

        public static FiyatFarkiAyari ToDomain(this FiyatFarkiAyariDto d) =>
            new(d.TemelAy, d.BKatsayisi, d.Bilesenler.Select(b => new FiyatFarkiBileseni(b.Grup, b.EndeksKodu, b.Agirlik)));

        public static SozlesmeDto ToDto(this Sozlesme s, string taseronUnvani) => new(
            s.Id,
            s.ProjeId,
            s.TaseronId,
            taseronUnvani,
            s.SozlesmeNo,
            s.Konu,
            s.SozlesmeTarihi,
            s.Durum,
            s.HesapProfili.ToDto(),
            s.SozlesmeBedeli,
            s.Kalemler.OrderBy(k => k.PozNo).Select(k => k.ToDto()).ToList(),
            s.IlkSozlesmeBedeli,
            Math.Round(s.IsArtisiOrani, 4),
            s.FiyatFarki is { } f
                ? new(f.TemelAy, f.BKatsayisi, f.Bilesenler.Select(b => new FiyatFarkiBileseniDto(b.Grup, b.EndeksKodu, b.Agirlik)).ToList())
                : null,
            s.IsProgrami.OrderBy(a => a.Ay).Select(a => new IsProgramiAyiDto(a.Ay, a.Tutar)).ToList(),
            s.OnayAsamalari.ToList());
    }
}
