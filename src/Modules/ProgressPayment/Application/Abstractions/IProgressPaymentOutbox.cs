using BuildingBlocks.Application.Messaging;

namespace Modules.ProgressPayment.Application.Abstractions
{
    /// <summary>Hakediş modülünün outbox'ı; mesaj modülün kendi veritabanı işlemiyle birlikte kaydedilir.</summary>
    public interface IProgressPaymentOutbox : IEventOutbox;
}
