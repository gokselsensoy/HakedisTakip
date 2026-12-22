using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Domain.SeedWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BuildingBlocks.Infrastructure.Persistence
{
    public class AuditableEntityInterceptor : SaveChangesInterceptor
    {
        private readonly ICurrentUserService _currentUserService;
        private readonly ICurrentTenant _currentTenant;

        public AuditableEntityInterceptor(ICurrentUserService currentUserService, ICurrentTenant currentTenant)
        {
            _currentUserService = currentUserService;
            _currentTenant = currentTenant;
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            UpdateEntities(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            UpdateEntities(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void UpdateEntities(DbContext? context)
        {
            if (context == null) return;

            var userId = _currentUserService.UserId;
            var utcNow = DateTime.UtcNow;

            foreach (var entry in context.ChangeTracker.Entries<Entity>())
            {
                // 0. FİRMA (TENANT): yeni kayda yazılır; başka firmanın kaydı hiçbir yoldan değiştirilemez.
                if (entry.Entity is ITenantEntity && entry.State is (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                {
                    var tenantId = _currentTenant.Id
                        ?? throw new InvalidOperationException("Firma bilinmeden firmaya ait kayıt yazılamaz.");
                    var property = entry.Property(nameof(ITenantEntity.TenantId));

                    if (entry.State == EntityState.Added)
                        property.CurrentValue = tenantId;
                    else if (!tenantId.Equals(property.OriginalValue) || !tenantId.Equals(property.CurrentValue))
                        throw new InvalidOperationException("Başka bir firmanın kaydı değiştirilemez.");
                }

                // 1. AUDIT (Oluşturma/Güncelleme Zamanları)
                if (entry.Entity is IAuditableEntity auditable)
                {
                    if (entry.State == EntityState.Added)
                    {
                        auditable.CreatedAt = utcNow;
                        auditable.CreatedBy = userId != Guid.Empty ? userId : null;
                    }

                    if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
                    {
                        auditable.LastModifiedAt = utcNow;
                        auditable.LastModifiedBy = userId != Guid.Empty ? userId : null;
                    }
                }

                // 2. SOFT DELETE
                // Not: Sadece ISoftDeletableEntity olanları yakalıyoruz
                if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletableEntity softDelete)
                {
                    entry.State = EntityState.Modified; // Silmeyi iptal et, güncellemeye çevir

                    softDelete.IsDeleted = true;
                    softDelete.DeletedAt = utcNow;
                    softDelete.DeletedBy = userId != Guid.Empty ? userId : null;

                    // Eğer FullAuditedEntity ise IsActive özelliğini de kapatabiliriz
                    if (entry.Entity is FullAuditedEntity fullAudit)
                    {
                        fullAudit.IsActive = false;
                    }
                }
            }
        }
    }
}
