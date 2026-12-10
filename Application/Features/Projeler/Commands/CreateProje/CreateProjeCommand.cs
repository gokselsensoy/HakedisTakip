using Application.Abstractions.Messaging;

namespace Application.Features.Projeler.Commands.CreateProje
{
    public record CreateProjeCommand(string Kod, string Ad, string? Konum, DateOnly? BaslangicTarihi) : ICommand<Guid>;
}
