using Domain.SeedWork;

namespace Domain.Events
{
    public record HakedisOnaylandiDomainEvent(
        Guid HakedisId,
        Guid SozlesmeId,
        int DonemNo,
        decimal NetOdenecekTutar) : IDomainEvent;
}
