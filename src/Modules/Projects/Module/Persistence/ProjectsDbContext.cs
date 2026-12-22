using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Projects.Contracts;
using Modules.Projects.Domain;

namespace Modules.Projects.Persistence;

public class ProjectsDbContext(DbContextOptions<ProjectsDbContext> options, IPublisher publisher, ICurrentTenant currentTenant)
    : ModuleDbContext(options, publisher, currentTenant)
{
    public const string SchemaName = "projects";
    public override string Schema => SchemaName;

    public DbSet<Project> Projects => Set<Project>();
}

internal class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Code).HasMaxLength(Project.CodeMaxLength);
        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
        builder.Property(p => p.Location).HasMaxLength(Project.LocationMaxLength);
        // Soft delete'li kayıtlar tekillik kontrolüne takılmasın.
        builder.HasIndex(p => new { p.TenantId, p.Code }).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}

internal class ProjectDirectory(ProjectsDbContext context) : IProjectDirectory
{
    public Task<ProjectSummary?> FindAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        context.Projects.AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => new ProjectSummary(p.Id, p.Code, p.Name, p.Location))
            .FirstOrDefaultAsync(cancellationToken);
}

internal class ProjectsDataCleaner(ProjectsDbContext context) : ITenantDataCleaner
{
    public int Order => 20;

    public Task ClearAsync(Guid tenantId, CancellationToken cancellationToken) =>
        context.Projects.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
}
