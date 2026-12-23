using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Takeoff.Contracts;
using Modules.Takeoff.Features;
using Modules.Takeoff.Persistence;
using Modules.Takeoff.Processing;

namespace Modules.Takeoff;

public static class TakeoffModule
{
    public static IServiceCollection AddTakeoffModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(TakeoffModule).Assembly);
        services.AddModuleDbContext<TakeoffDbContext>(configuration, TakeoffDbContext.SchemaName);
        services.AddScoped<ITenantDataCleaner, TakeoffDataCleaner>();
        services.AddScoped<TakeoffService>();
        services.AddScoped<ITakeoffQuantities, TakeoffQuantities>();

        services.AddHttpClient<IGeometryAnalyzer, AecWorkerClient>(http => http.Timeout = TimeSpan.FromMinutes(10));
        services.AddSingleton<RevisionProcessor>();
        services.AddSingleton<RevisionQueueSignal>();
        services.AddHostedService<RevisionProcessingService>();
        return services;
    }
}
