using Application.Features.Sozlesmeler.DTOs;
using Domain.Entities.Sozlesmeler;

namespace Application.Features.Sozlesmeler.Mappings
{
    public static class SozlesmeMappings
    {
        public static SozlesmeKalemiDto ToDto(this SozlesmeKalemi k) =>
            new(k.Id, k.PozNo, k.Tanim, k.Birim, k.Miktar, k.BirimFiyat, k.Tutar);

        public static SozlesmeDto ToDto(this Sozlesme s, string taseronUnvani) => new(
            s.Id,
            s.ProjeId,
            s.TaseronId,
            taseronUnvani,
            s.SozlesmeNo,
            s.Konu,
            s.SozlesmeTarihi,
            s.Durum,
            s.KesintiOranlari.TeminatOrani,
            s.KesintiOranlari.KdvOrani,
            s.KesintiOranlari.KdvTevkifatOrani,
            s.SozlesmeBedeli,
            s.Kalemler.OrderBy(k => k.PozNo).Select(k => k.ToDto()).ToList());
    }
}
