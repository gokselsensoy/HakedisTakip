using MediatR;

namespace BuildingBlocks.Application.Messaging
{
    /// <summary>
    /// Modüller arası olay. Kaydı üreten işlemle aynı transaction'da outbox tablosuna yazılır, commit sonrası
    /// yayınlanır. Teslim "en az bir kez"dir: işleyiciler tekrar çağrılmaya dayanıklı olmalıdır.
    /// </summary>
    public interface IIntegrationEvent : INotification
    {
        Guid EventId { get; }
    }

    public interface IEventOutbox
    {
        void Enqueue(IIntegrationEvent integrationEvent);
    }
}
