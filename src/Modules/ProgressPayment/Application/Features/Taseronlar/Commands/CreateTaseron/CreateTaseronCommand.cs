using BuildingBlocks.Application.Messaging;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Commands.CreateTaseron
{
    public record CreateTaseronCommand(
        string Unvan,
        string VergiNo,
        string? YetkiliKisi,
        string? Telefon,
        string? Eposta) : ICommand<Guid>;
}
