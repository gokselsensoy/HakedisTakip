namespace Application.Features.Projeler.DTOs
{
    public record ProjeDto(Guid Id, string Kod, string Ad, string? Konum, DateOnly? BaslangicTarihi);
}
