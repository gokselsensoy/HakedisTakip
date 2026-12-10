using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Domain.Repositories;
using Domain.SeedWork;
using Infrastructure.Persistence.Context;
using Infrastructure.Persistence.Interceptors;
using Infrastructure.Persistence.QueryRepositories;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DependencyInjection
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddScoped<AuditableEntityInterceptor>();

            // Bu template PostgreSQL (Npgsql) için sabitlenmiştir. Farklı bir sağlayıcı gerekiyorsa
            // burayı ve ilgili NuGet paketini bilinçli olarak değiştirin.
            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
                options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
            });

            services.AddScoped<IUnitOfWork>(sp =>
                sp.GetRequiredService<ApplicationDbContext>());

            services.AddScoped(typeof(IRepository<>), typeof(BaseRepository<>));

            // Komut tarafı (aggregate repository'leri)
            services.AddScoped<IProjeRepository, ProjeRepository>();
            services.AddScoped<ITaseronRepository, TaseronRepository>();
            services.AddScoped<ISozlesmeRepository, SozlesmeRepository>();
            services.AddScoped<IHakedisRepository, HakedisRepository>();

            // Sorgu tarafı (DTO dönen okuma repository'leri)
            services.AddScoped<IProjeQueryRepository, ProjeQueryRepository>();
            services.AddScoped<ITaseronQueryRepository, TaseronQueryRepository>();
            services.AddScoped<ISozlesmeQueryRepository, SozlesmeQueryRepository>();
            services.AddScoped<IHakedisQueryRepository, HakedisQueryRepository>();

            // Hakediş raporları (her format ayrı bir IHakedisRaporuOlusturucu; handler formata göre seçer)
            services.AddSingleton<IHakedisRaporuOlusturucu, HakedisExcelRaporuOlusturucu>();
            services.AddSingleton<IHakedisRaporuOlusturucu, HakedisPdfRaporuOlusturucu>();

            return services;
        }
    }
}
