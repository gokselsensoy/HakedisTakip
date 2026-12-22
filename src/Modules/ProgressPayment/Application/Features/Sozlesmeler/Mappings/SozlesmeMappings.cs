using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Mappings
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
            s.HesapProfili.ToDto(),
            s.SozlesmeBedeli,
            s.Kalemler.OrderBy(k => k.PozNo).Select(k => k.ToDto()).ToList());
    }
}
