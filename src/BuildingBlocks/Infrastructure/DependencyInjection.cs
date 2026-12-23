using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Files;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Persistence;
using BuildingBlocks.Infrastructure.Services;
using BuildingBlocks.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBuildingBlocks(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<ICurrentTenant, CurrentTenant>();
            services.AddScoped<AuditableEntityInterceptor>();
            services.AddSingleton<IFileStorage, DiskFileStorage>();
            return services;
        }

        /// <summary>
        /// Modülün DbContext'ini kaydeder. Migration geçmişi varsayılan olarak modülün kendi şemasında tutulur;
        /// böylece modüller birbirinden bağımsız migrate edilir.
        /// </summary>
        public static IServiceCollection AddModuleDbContext<TContext>(
            this IServiceCollection services, IConfiguration configuration, string historySchema) where TContext : ModuleDbContext
        {
            services.AddDbContext<TContext>((sp, options) => options
                .UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", historySchema))
                .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));
            services.AddScoped<OutboxProcessor<TContext>>();
            return services;
        }
    }
}
