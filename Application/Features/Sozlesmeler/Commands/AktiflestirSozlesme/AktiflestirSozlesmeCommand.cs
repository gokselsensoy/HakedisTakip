using Application.Abstractions.Messaging;
using MediatR;

namespace Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme
{
    public record AktiflestirSozlesmeCommand(Guid SozlesmeId) : ICommand<Unit>;
}
