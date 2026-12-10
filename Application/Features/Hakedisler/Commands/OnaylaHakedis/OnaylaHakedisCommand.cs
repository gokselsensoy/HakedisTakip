using Application.Abstractions.Messaging;
using MediatR;

namespace Application.Features.Hakedisler.Commands.OnaylaHakedis
{
    /// <summary>Onaydaki hakedişi kesinleştirir ve kilitler.</summary>
    public record OnaylaHakedisCommand(Guid HakedisId) : ICommand<Unit>;
}
