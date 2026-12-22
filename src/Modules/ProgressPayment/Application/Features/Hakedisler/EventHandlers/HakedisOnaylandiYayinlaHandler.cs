using MediatR;
using Modules.ProgressPayment.Application.Abstractions;
using Modules.ProgressPayment.Contracts;
using Modules.ProgressPayment.Domain.Events;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.EventHandlers
{
    /// <summary>
    /// Onayı modül dışına duyurur. Olay, onayla aynı transaction'da outbox'a yazılır: onay geri alınırsa
    /// bildirim de gitmez, uygulama çökerse bildirim kaybolmaz.
    /// </summary>
    public class HakedisOnaylandiYayinlaHandler(IProgressPaymentOutbox outbox) : INotificationHandler<HakedisOnaylandiDomainEvent>
    {
        public Task Handle(HakedisOnaylandiDomainEvent e, CancellationToken cancellationToken)
        {
            outbox.Enqueue(new PaymentApprovedIntegrationEvent(
                Guid.NewGuid(), e.HakedisId, e.SozlesmeId, e.DonemNo, e.NetOdenecekTutar));
            return Task.CompletedTask;
        }
    }
}
