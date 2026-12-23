namespace Modules.ProgressPayment.Application.Features.Taseronlar.DTOs
{
    public record TaseronDto(Guid Id, string Unvan, string VergiNo, string? YetkiliKisi, string? Telefon, string? Eposta,
        string? VergiDairesi, string? Adres, string? Ilce, string? Il);
}
