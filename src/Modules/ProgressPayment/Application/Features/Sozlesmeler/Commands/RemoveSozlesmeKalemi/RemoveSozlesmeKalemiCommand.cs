using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.RemoveSozlesmeKalemi
{
    public record RemoveSozlesmeKalemiCommand(Guid SozlesmeId, Guid KalemId) : ICommand<Unit>;
}
