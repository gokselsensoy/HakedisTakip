using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Events
{
    public record HakedisOnaylandiDomainEvent(
        Guid HakedisId,
        Guid SozlesmeId,
        int DonemNo,
        decimal NetOdenecekTutar) : IDomainEvent;
}
