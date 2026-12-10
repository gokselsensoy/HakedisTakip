using Application.Abstractions.Messaging;
using MediatR;

namespace Application.Features.Hakedisler.Commands.OnayaGonderHakedis
{
    /// <summary>Taslak hakedişi kontrol/onaya gönderir; bu andan itibaren düzenlenemez.</summary>
    public record OnayaGonderHakedisCommand(Guid HakedisId) : ICommand<Unit>;
}
