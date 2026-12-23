using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Takeoff.Domain;
using System.Text.Json;

namespace Modules.Takeoff.Persistence;

public class TakeoffDbContext(DbContextOptions<TakeoffDbContext> options, IPublisher publisher, ICurrentTenant currentTenant)
    : ModuleDbContext(options, publisher, currentTenant)
{
    public const string SchemaName = "takeoff";
    public override string Schema => SchemaName;

    public DbSet<IfcModel> Models => Set<IfcModel>();
    public DbSet<ModelRevision> Revisions => Set<ModelRevision>();
    public DbSet<MappingRule> MappingRules => Set<MappingRule>();
    public DbSet<MatchDecision> MatchDecisions => Set<MatchDecision>();

    /// <summary>TenantId taşımaz; yalnız firma filtresinden geçmiş bir revizyonun Id'siyle okunur.</summary>
    internal DbSet<ModelElement> Elements => Set<ModelElement>();
}

internal static class JsonColumn
{
    /// <summary>Değiştirilmeyen, bir bütün olarak yazılan veri için jsonb sütunu.</summary>
    public static PropertyBuilder<T> IsJson<T>(this PropertyBuilder<T> property) => property.HasColumnType("jsonb").HasConversion(
        v => JsonSerializer.Serialize(v, JsonSerializerOptions.Web),
        json => JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web)!,
        new ValueComparer<T>((a, b) => ReferenceEquals(a, b), v => v == null ? 0 : v.GetHashCode(), v => v));
}

internal class IfcModelConfiguration : IEntityTypeConfiguration<IfcModel>
{
    public void Configure(EntityTypeBuilder<IfcModel> builder)
    {
        builder.ToTable("IfcModels");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Name).HasMaxLength(IfcModel.NameMaxLength);
        builder.HasIndex(m => new { m.TenantId, m.ProjectId, m.Name }).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}

internal class ModelRevisionConfiguration : IEntityTypeConfiguration<ModelRevision>
{
    public void Configure(EntityTypeBuilder<ModelRevision> builder)
    {
        builder.ToTable("ModelRevisions");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Label).HasMaxLength(ModelRevision.LabelMaxLength);
        builder.Property(r => r.FileName).HasMaxLength(ModelRevision.FileNameMaxLength);
        builder.Property(r => r.StorageKey).HasMaxLength(100);
        builder.Property(r => r.Sha256).HasMaxLength(64);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.GeometryStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Error).HasMaxLength(ModelRevision.ErrorMaxLength);
        builder.Property(r => r.GeometryError).HasMaxLength(ModelRevision.ErrorMaxLength);
        builder.Property(r => r.IfcSchema).HasMaxLength(20);
        builder.Property(r => r.Readiness).IsJson();
        builder.Property(r => r.Approval).IsJson();
        builder.HasOne<IfcModel>().WithMany().HasForeignKey(r => r.ModelId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => new { r.ModelId, r.Number }).IsUnique();
        builder.HasIndex(r => r.CreatedAt).HasFilter("\"Status\" IN ('Queued', 'Reading')");
    }
}

internal class ModelElementConfiguration : IEntityTypeConfiguration<ModelElement>
{
    public void Configure(EntityTypeBuilder<ModelElement> builder)
    {
        builder.ToTable("ModelElements");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.GlobalId).HasMaxLength(64);
        builder.Property(e => e.IfcClass).HasMaxLength(100);
        builder.Property(e => e.PredefinedType).HasMaxLength(100);
        builder.Property(e => e.ConcreteClass).HasMaxLength(20);
        foreach (var text in new[] { nameof(ModelElement.Name), nameof(ModelElement.TypeName), nameof(ModelElement.Storey), nameof(ModelElement.Materials), nameof(ModelElement.ClassificationCode) })
            builder.Property(text).HasMaxLength(ModelElement.TextMaxLength);
        builder.Property(e => e.StoreyElevation).HasPrecision(12, 3);
        builder.Property(e => e.Quantities).IsJson();
        builder.Property(e => e.Geometry).IsJson();
        builder.Ignore(e => e.DisplayName);
        builder.HasOne<ModelRevision>().WithMany().HasForeignKey(e => e.RevisionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.RevisionId, e.GlobalId }).IsUnique();
    }
}

internal class MappingRuleConfiguration : IEntityTypeConfiguration<MappingRule>
{
    public void Configure(EntityTypeBuilder<MappingRule> builder)
    {
        builder.ToTable("MappingRules");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.IfcClass).HasMaxLength(100);
        builder.Property(r => r.PredefinedType).HasMaxLength(100);
        builder.Property(r => r.MaterialContains).HasMaxLength(100);
        builder.Property(r => r.ConcreteClass).HasMaxLength(20);
        builder.Property(r => r.TypeName).HasMaxLength(ModelElement.TextMaxLength);
        builder.Property(r => r.PozCode).HasMaxLength(SharedKernel.PozCode.MaxLength);
        builder.Property(r => r.Basis).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Factor).HasPrecision(9, 4);
    }
}

internal class MatchDecisionConfiguration : IEntityTypeConfiguration<MatchDecision>
{
    public void Configure(EntityTypeBuilder<MatchDecision> builder)
    {
        builder.ToTable("MatchDecisions");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.BaseGlobalId).HasMaxLength(64);
        builder.Property(d => d.TargetGlobalId).HasMaxLength(64);
        builder.HasOne<ModelRevision>().WithMany().HasForeignKey(d => d.BaseRevisionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ModelRevision>().WithMany().HasForeignKey(d => d.TargetRevisionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(d => new { d.BaseRevisionId, d.TargetRevisionId, d.BaseGlobalId, d.TargetGlobalId }).IsUnique();
    }
}

internal class TakeoffDataCleaner(TakeoffDbContext context, IFileStorage files) : ITenantDataCleaner
{
    public int Order => 5; // sözleşme ve projelerden önce

    public async Task ClearAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        // Revizyonlar, elemanlar ve eşleşme kararları cascade ile silinir.
        var keys = await context.Revisions.IgnoreQueryFilters().Where(r => r.TenantId == tenantId).Select(r => r.StorageKey).ToListAsync(cancellationToken);
        await context.MappingRules.IgnoreQueryFilters().Where(r => r.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await context.Models.IgnoreQueryFilters().Where(m => m.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        foreach (var key in keys) await files.DeleteAsync(key, cancellationToken);
    }
}
