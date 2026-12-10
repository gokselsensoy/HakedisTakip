using Application.Abstractions.Messaging;
using MediatR;

namespace Application.Features.Sozlesmeler.Commands.RemoveSozlesmeKalemi
{
    public record RemoveSozlesmeKalemiCommand(Guid SozlesmeId, Guid KalemId) : ICommand<Unit>;
}
