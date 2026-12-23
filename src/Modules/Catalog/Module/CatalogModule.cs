using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Catalog.Contracts;
using Modules.Catalog.Features;
using Modules.Catalog.Persistence;

namespace Modules.Catalog;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(CatalogModule).Assembly);
        services.AddModuleDbContext<CatalogDbContext>(configuration, CatalogDbContext.SchemaName);
        services.AddScoped<ICatalogPrices, CatalogPriceReader>();
        services.AddScoped<IMeasurementRules, MeasurementRulesReader>();
        services.AddScoped<ITenantDataCleaner, CatalogDataCleaner>();
        return services;
    }
}
