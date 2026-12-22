using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Application.Abstractions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;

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
    }
}
