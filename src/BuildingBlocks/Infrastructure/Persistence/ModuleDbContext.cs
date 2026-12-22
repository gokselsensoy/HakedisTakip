using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Domain.SeedWork;
using BuildingBlocks.Infrastructure.Outbox;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Reflection;

namespace BuildingBlocks.Infrastructure.Persistence
{
    public static class QueryFilters
    {
        public const string SoftDelete = "SoftDelete";
        public const string Tenant = "Tenant";
    }

    /// <summary>
    /// Modül DbContext'lerinin tabanı: modülün kendi şeması, firma ve soft delete filtreleri, domain event
    /// yayını ve outbox. Filtreler adlandırılmıştır; soft delete'i kapatan bir sorgu firma filtresini kapatmaz.
    /// </summary>
    public abstract class ModuleDbContext : DbContext, IUnitOfWork, IEventOutbox
    {
        private readonly IPublisher _publisher;
        private readonly ICurrentTenant _currentTenant;
        private IDbContextTransaction? _currentTransaction;

        protected ModuleDbContext(DbContextOptions options, IPublisher publisher, ICurrentTenant currentTenant) : base(options)
        {
            _publisher = publisher;
            _currentTenant = currentTenant;
        }

        public abstract string Schema { get; }

        /// <summary>Firma bilinmiyorsa Guid.Empty: hiçbir firmaya ait kayıt görünmez.</summary>
        protected Guid CurrentTenantId => _currentTenant.Id ?? Guid.Empty;

        public void Enqueue(IIntegrationEvent integrationEvent) =>
            Set<OutboxMessage>().Add(OutboxMessage.From(integrationEvent,
                _currentTenant.Id ?? throw new InvalidOperationException("Firma bilinmeden olay yayınlanamaz.")));

        #region UnitOfWork
        public bool HasActiveTransaction => _currentTransaction != null;

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_currentTransaction != null)
            {
                // Zaten bir transaction varsa (iç içe çağrılırsa) bir şey yapma
                return;
            }

            _currentTransaction = await Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (_currentTransaction == null)
                    throw new InvalidOperationException("Aktif bir transaction bulunamadı.");

                await _currentTransaction.CommitAsync(cancellationToken);
            }
            finally
            {
                if (_currentTransaction != null)
                {
                    await _currentTransaction.DisposeAsync();
                    _currentTransaction = null;
                }
            }
        }

        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (_currentTransaction == null)
                    throw new InvalidOperationException("Aktif bir transaction bulunamadı.");

                await _currentTransaction.RollbackAsync(cancellationToken);
            }
            finally
            {
                if (_currentTransaction != null)
                {
                    await _currentTransaction.DisposeAsync();
                    _currentTransaction = null;
                }
            }
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await PublishDomainEventsAsync(cancellationToken);
            return await base.SaveChangesAsync(cancellationToken);
        }
        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema(Schema);
            modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<OutboxMessage>(o =>
            {
                o.ToTable("OutboxMessages");
                o.HasKey(m => m.Id);
                o.Property(m => m.Id).ValueGeneratedNever();
                o.Property(m => m.Type).HasMaxLength(300);
                o.Property(m => m.Payload).HasColumnType("jsonb");
                o.Property(m => m.LastError).HasMaxLength(2000);
                o.HasIndex(m => m.OccurredAt).HasFilter("\"ProcessedAt\" IS NULL");
            });

            foreach (var clrType in modelBuilder.Model.GetEntityTypes()
                         .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType) && !t.IsOwned())
                         .Select(t => t.ClrType)
                         .ToList())
            {
                // Entity'ler Id'lerini domain'de (Guid.NewGuid()) kendileri alır. EF'e bunu söylemezsek, takip edilen
                // bir aggregate'in koleksiyonuna eklenen YENİ çocuk kaydı dolu Id'si yüzünden "mevcut kayıt" sanar
                // ve INSERT yerine UPDATE üretir (DbUpdateConcurrencyException).
                modelBuilder.Entity(clrType).Property(nameof(Entity.Id)).ValueGeneratedNever();

                if (typeof(ISoftDeletableEntity).IsAssignableFrom(clrType))
                    Invoke(nameof(ApplySoftDeleteFilter), clrType, modelBuilder);
                if (typeof(ITenantEntity).IsAssignableFrom(clrType))
                    Invoke(nameof(ApplyTenantFilter), clrType, modelBuilder);
            }
        }

        private void Invoke(string method, Type clrType, ModelBuilder modelBuilder) =>
            typeof(ModuleDbContext).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!
                .MakeGenericMethod(clrType).Invoke(this, [modelBuilder]);

        private void ApplySoftDeleteFilter<T>(ModelBuilder modelBuilder) where T : class, ISoftDeletableEntity =>
            modelBuilder.Entity<T>().HasQueryFilter(QueryFilters.SoftDelete, e => !e.IsDeleted);

        // CurrentTenantId context örneğinin üyesidir; EF her sorguda o anki değeri parametre olarak geçirir.
        private void ApplyTenantFilter<T>(ModelBuilder modelBuilder) where T : class, ITenantEntity
        {
            modelBuilder.Entity<T>().HasQueryFilter(QueryFilters.Tenant, e => e.TenantId == CurrentTenantId);
            modelBuilder.Entity<T>().HasIndex(e => e.TenantId);
        }

        private async Task PublishDomainEventsAsync(CancellationToken cancellationToken)
        {
            // Takip edilen (tracked) Entity'leri bul
            var domainEntities = ChangeTracker
                .Entries<Entity>()
                .Select(entry => entry.Entity)
                .Where(entity => entity.DomainEvents.Any())
                .ToList();

            // Tüm event'leri topla
            var domainEvents = domainEntities
                .SelectMany(entity => entity.DomainEvents)
                .ToList();

            // Event'leri temizle ki tekrar fırlatılmasın
            domainEntities.ForEach(entity => entity.ClearDomainEvents());

            // MediatR aracılığıyla event'leri "yayınla" (publish)
            // Bu event'leri dinleyen Handler'lar (örn: HakedisOnaylandiBildirimHandler) çalışır
            foreach (var domainEvent in domainEvents)
            {
                await _publisher.Publish(domainEvent, cancellationToken);
            }
        }
    }
}
