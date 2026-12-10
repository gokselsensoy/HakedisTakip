using Application.Abstractions.Messaging;
using MediatR;

namespace Application.Features.Hakedisler.Commands.ReddetHakedis
{
    /// <summary>Onaydaki hakedişi gerekçesiyle taslağa geri gönderir.</summary>
    public record ReddetHakedisCommand(Guid HakedisId, string RedNotu) : ICommand<Unit>;
}
