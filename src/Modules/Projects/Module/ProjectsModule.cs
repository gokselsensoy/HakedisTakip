using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.Contracts;
using Modules.Projects.Persistence;

namespace Modules.Projects;

public static class ProjectsModule
{
    public static IServiceCollection AddProjectsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(ProjectsModule).Assembly);
        services.AddModuleDbContext<ProjectsDbContext>(configuration, ProjectsDbContext.SchemaName);
        services.AddScoped<IProjectDirectory, ProjectDirectory>();
        services.AddScoped<ITenantDataCleaner, ProjectsDataCleaner>();
        return services;
    }
}
