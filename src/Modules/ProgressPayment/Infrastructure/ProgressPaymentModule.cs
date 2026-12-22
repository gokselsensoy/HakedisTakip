using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Domain.SeedWork;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.ProgressPayment.Application.Abstractions;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Abstractions.Services;
using Modules.ProgressPayment.Domain.Repositories;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Modules.ProgressPayment.Infrastructure.Persistence.QueryRepositories;
using Modules.ProgressPayment.Infrastructure.Persistence.Repositories;
using Modules.ProgressPayment.Infrastructure.Reports;
using System.Reflection;

namespace Modules.ProgressPayment.Infrastructure
{
    public static class ProgressPaymentModule
    {
        public static readonly Assembly ApplicationAssembly = typeof(IProgressPaymentOutbox).Assembly;

        public static IServiceCollection AddProgressPaymentModule(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddValidatorsFromAssembly(ApplicationAssembly);

            // Migration geçmişi, modüle taşınmadan önceki yerinde (public) kalır: eski veritabanları kaldığı yerden devam eder.
            services.AddModuleDbContext<ProgressPaymentDbContext>(configuration, historySchema: "public");
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ProgressPaymentDbContext>());
            services.AddScoped<IProgressPaymentOutbox>(sp => sp.GetRequiredService<ProgressPaymentDbContext>());
            services.AddScoped<ITenantDataCleaner, ProgressPaymentDataCleaner>();

            services.AddScoped(typeof(IRepository<>), typeof(BaseRepository<>));
            services.AddScoped<ITaseronRepository, TaseronRepository>();
            services.AddScoped<ISozlesmeRepository, SozlesmeRepository>();
            services.AddScoped<IHakedisRepository, HakedisRepository>();

            services.AddScoped<ITaseronQueryRepository, TaseronQueryRepository>();
            services.AddScoped<ISozlesmeQueryRepository, SozlesmeQueryRepository>();
            services.AddScoped<IHakedisQueryRepository, HakedisQueryRepository>();

            // Her rapor formatı ayrı bir IHakedisRaporuOlusturucu; handler formata göre seçer.
            services.AddSingleton<IHakedisRaporuOlusturucu, HakedisExcelRaporuOlusturucu>();
            services.AddSingleton<IHakedisRaporuOlusturucu, HakedisPdfRaporuOlusturucu>();

            return services;
        }
    }

    internal class ProgressPaymentDataCleaner(ProgressPaymentDbContext context) : ITenantDataCleaner
    {
        public int Order => 10;

        public async Task ClearAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            // Kalem ve kesintiler veritabanında cascade ile silinir.
            await context.Hakedisler.IgnoreQueryFilters().Where(h => h.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
            await context.Sozlesmeler.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
            await context.Taseronlar.IgnoreQueryFilters().Where(t => t.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
