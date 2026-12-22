using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.RemoveHakedisKesintisi
{
    /// <summary>Taslak hakedişten bir kesintiyi kaldırır.</summary>
    public record RemoveHakedisKesintisiCommand(Guid HakedisId, Guid KesintiId) : ICommand<Unit>;
}
