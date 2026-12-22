using Modules.ProgressPayment.Domain.Enums;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs
{
    public record SozlesmeKalemiDto(
        Guid Id,
        string PozNo,
        string Tanim,
        string Birim,
        decimal Miktar,
        decimal BirimFiyat,
        decimal Tutar);

    public record SozlesmeDto(
        Guid Id,
        Guid ProjeId,
        Guid TaseronId,
        string TaseronUnvani,
        string SozlesmeNo,
        string Konu,
        DateOnly SozlesmeTarihi,
        SozlesmeDurumu Durum,
        HesapProfiliDto Profil,
        decimal SozlesmeBedeli,
        List<SozlesmeKalemiDto> Kalemler);

    public record SozlesmeListeDto(
        Guid Id,
        Guid ProjeId,
        string SozlesmeNo,
        string Konu,
        string TaseronUnvani,
        DateOnly SozlesmeTarihi,
        SozlesmeDurumu Durum,
        decimal SozlesmeBedeli);
}
