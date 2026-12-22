using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnaylaHakedis
{
    /// <summary>Onaydaki hakedişi kesinleştirir ve kilitler.</summary>
    public record OnaylaHakedisCommand(Guid HakedisId) : ICommand<Unit>;
}
