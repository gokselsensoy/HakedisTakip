using Application.Abstractions.Messaging;

namespace Application.Features.Taseronlar.Commands.CreateTaseron
{
    public record CreateTaseronCommand(
        string Unvan,
        string VergiNo,
        string? YetkiliKisi,
        string? Telefon,
        string? Eposta) : ICommand<Guid>;
}
