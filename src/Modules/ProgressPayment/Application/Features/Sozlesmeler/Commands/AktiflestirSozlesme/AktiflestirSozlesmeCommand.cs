using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme
{
    public record AktiflestirSozlesmeCommand(Guid SozlesmeId) : ICommand<Unit>;
}
