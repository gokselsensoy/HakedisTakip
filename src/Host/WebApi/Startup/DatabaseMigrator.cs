using Microsoft.EntityFrameworkCore;
using Modules.Catalog.Persistence;
using Modules.Identity.Persistence;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Modules.Projects.Persistence;
using Modules.Takeoff.Persistence;
using Modules.Tender.Persistence;

namespace WebApi.Startup
{
    public static class DatabaseMigrator
    {
        /// <summary>
        /// Modülleri sırayla migrate eder. Sıra önemlidir: ProgressPayment, eski ortak şemadaki Projeler tablosuna
        /// bağını koparır; ardından Projects bu tabloyu kendi şemasına taşır.
        /// </summary>
        public static async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            await using var scope = services.CreateAsyncScope();
            foreach (var type in new[]
                     {
                         typeof(ProgressPaymentDbContext), typeof(ProjectsDbContext),
                         typeof(CatalogDbContext), typeof(TakeoffDbContext), typeof(TenderDbContext), typeof(AppIdentityDbContext)
                     })
            {
                var context = (DbContext)scope.ServiceProvider.GetRequiredService(type);
                await context.Database.MigrateAsync(cancellationToken);
            }
        }
    }
}
