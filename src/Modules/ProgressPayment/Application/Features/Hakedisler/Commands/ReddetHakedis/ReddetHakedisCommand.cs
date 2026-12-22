using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.ReddetHakedis
{
    /// <summary>Onaydaki hakedişi gerekçesiyle taslağa geri gönderir.</summary>
    public record ReddetHakedisCommand(Guid HakedisId, string RedNotu) : ICommand<Unit>;
}
