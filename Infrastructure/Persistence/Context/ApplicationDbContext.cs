using Domain.Entities.Hakedisler;
using Domain.Entities.Projeler;
using Domain.Entities.Sozlesmeler;
using Domain.Entities.Taseronlar;
using Domain.SeedWork;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Expressions;
using System.Reflection;

namespace Infrastructure.Persistence.Context
{
    public class ApplicationDbContext : DbContext, IUnitOfWork
    {
        private readonly IPublisher _publisher;
        private IDbContextTransaction? _currentTransaction;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IPublisher publisher) : base(options)
        {
            _publisher = publisher;
        }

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

        public DbSet<Proje> Projeler => Set<Proje>();
        public DbSet<Taseron> Taseronlar => Set<Taseron>();
        public DbSet<Sozlesme> Sozlesmeler => Set<Sozlesme>();
        public DbSet<Hakedis> Hakedisler => Set<Hakedis>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            //modelBuilder.HasPostgresExtension("postgis");

            // Önce Assembly konfigürasyonlarını uygula
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            base.OnModelCreating(modelBuilder);

            // *** ID'LER UYGULAMADA ÜRETİLİR ***
            // Entity'ler Id'lerini domain'de (Guid.NewGuid()) kendileri alır. EF'e bunu söylemezsek,
            // takip edilen bir aggregate'in koleksiyonuna eklenen YENİ çocuk kaydı (ör. SozlesmeKalemi)
            // dolu Id'si yüzünden "mevcut kayıt" sanar ve INSERT yerine UPDATE üretir
            // (DbUpdateConcurrencyException: expected to affect 1 row, affected 0).
            foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                         .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType) && !t.IsOwned()))
            {
                modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
            }

            // *** GLOBAL QUERY FILTER (SOFT DELETE) ***
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (typeof(ISoftDeletableEntity).IsAssignableFrom(entityType.ClrType))
                {
                    var parameter = Expression.Parameter(entityType.ClrType, "e");
                    var propertyMethodInfo = typeof(EF).GetMethod("Property")?.MakeGenericMethod(typeof(bool));
                    var isDeletedProperty = Expression.Call(propertyMethodInfo, parameter, Expression.Constant("IsDeleted"));

                    // IsDeleted == true görülmek istendiği zaman sorguda IgnoreQueryFilters eklenecek.
                    // e => e.IsDeleted == false
                    BinaryExpression compareExpression = Expression.MakeBinary(ExpressionType.Equal, isDeletedProperty, Expression.Constant(false));
                    var lambda = Expression.Lambda(compareExpression, parameter);

                    modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
                }
            }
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
