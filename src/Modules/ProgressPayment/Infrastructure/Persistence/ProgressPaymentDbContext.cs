using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Application.Abstractions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;

using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.Endeksler;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Infrastructure.Persistence.Denetim;

namespace Modules.ProgressPayment.Infrastructure.Persistence
{
    public class ProgressPaymentDbContext(
        DbContextOptions<ProgressPaymentDbContext> options, IPublisher publisher, ICurrentTenant currentTenant)
        : ModuleDbContext(options, publisher, currentTenant), IProgressPaymentOutbox
    {
        public const string SchemaName = "progress_payment";
        public override string Schema => SchemaName;

        public DbSet<Taseron> Taseronlar => Set<Taseron>();
        public DbSet<Sozlesme> Sozlesmeler => Set<Sozlesme>();
        public DbSet<Hakedis> Hakedisler => Set<Hakedis>();
        public DbSet<EndeksDegeri> Endeksler => Set<EndeksDegeri>();
        public DbSet<IsDegisikligi> IsDegisiklikleri => Set<IsDegisikligi>();
        public DbSet<EkDosya> EkDosyalar => Set<EkDosya>();
        public DbSet<OdemeTakibi> OdemeTakipleri => Set<OdemeTakibi>();
        public DbSet<TeminatIadesi> TeminatIadeleri => Set<TeminatIadesi>();

        /// <summary>Yalnız eklenir; UPDATE ve DELETE veritabanı trigger'ıyla engellenir.</summary>
        public DbSet<DenetimKaydi> DenetimKayitlari => Set<DenetimKaydi>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // DenetimKaydi bir Entity değildir (bileşik anahtar), taban sınıf filtre eklemez.
            modelBuilder.Entity<DenetimKaydi>().HasQueryFilter(QueryFilters.Tenant, k => k.TenantId == CurrentTenantId);
        }
    }
}
