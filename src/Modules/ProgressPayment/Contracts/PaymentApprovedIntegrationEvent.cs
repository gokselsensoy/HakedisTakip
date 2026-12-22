using BuildingBlocks.Application.Messaging;

namespace Modules.ProgressPayment.Contracts
{
    /// <summary>Hakediş onaylandı ve kilitlendi.</summary>
    public record PaymentApprovedIntegrationEvent(
        Guid EventId,
        Guid PaymentId,
        Guid ContractId,
        int PeriodNo,
        decimal NetPayable) : IIntegrationEvent;
}
