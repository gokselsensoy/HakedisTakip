using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Tender.Persistence;

namespace Modules.Tender;

public static class TenderModule
{
    public static IServiceCollection AddTenderModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(TenderModule).Assembly);
        services.AddModuleDbContext<TenderDbContext>(configuration, TenderDbContext.SchemaName);
        services.AddScoped<ITenantDataCleaner, TenderDataCleaner>();
        return services;
    }
}
