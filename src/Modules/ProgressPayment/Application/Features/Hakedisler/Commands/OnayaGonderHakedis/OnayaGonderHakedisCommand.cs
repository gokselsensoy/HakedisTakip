using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnayaGonderHakedis
{
    /// <summary>Taslak hakedişi kontrol/onaya gönderir; bu andan itibaren düzenlenemez.</summary>
    public record OnayaGonderHakedisCommand(Guid HakedisId) : ICommand<Unit>;
}
