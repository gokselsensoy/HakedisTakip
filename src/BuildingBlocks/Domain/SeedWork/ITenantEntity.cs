namespace BuildingBlocks.Domain.SeedWork
{
    /// <summary>
    /// Bir firmaya (tenant) ait kayıt. TenantId'yi iş kodu atamaz: kayıt sırasında interceptor yazar,
    /// sorgularda ModuleDbContext filtreler (ADR-002).
    /// </summary>
    public interface ITenantEntity
    {
        Guid TenantId { get; }
    }

    /// <summary>Firmaya ait, denetim alanları ve soft delete'i olan aggregate kökü.</summary>
    public abstract class TenantAggregateRoot : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid TenantId { get; private set; }
    }
}
