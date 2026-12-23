using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Tender.Domain;
using System.Text.Json;

namespace Modules.Tender.Persistence;

public class TenderDbContext(DbContextOptions<TenderDbContext> options, IPublisher publisher, ICurrentTenant currentTenant)
    : ModuleDbContext(options, publisher, currentTenant)
{
    public const string SchemaName = "tender";
    public override string Schema => SchemaName;

    public DbSet<TenderFile> Tenders => Set<TenderFile>();
    public DbSet<TenderDocument> Documents => Set<TenderDocument>();
}

internal class TenderFileConfiguration : IEntityTypeConfiguration<TenderFile>
{
    public void Configure(EntityTypeBuilder<TenderFile> builder)
    {
        builder.ToTable("Tenders");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(TenderFile.NameMaxLength);
        builder.Property(t => t.RegistrationNo).HasMaxLength(TenderFile.RegistrationNoMaxLength);
        builder.Property(t => t.Bands).IsJson();
        builder.HasIndex(t => new { t.TenantId, t.ProjectId });
    }
}

internal class TenderDocumentConfiguration : IEntityTypeConfiguration<TenderDocument>
{
    public void Configure(EntityTypeBuilder<TenderDocument> builder)
    {
        builder.ToTable("Documents");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.FileName).HasMaxLength(TenderDocument.FileNameMaxLength);
        builder.Property(d => d.StorageKey).HasMaxLength(100);
        builder.Property(d => d.Sha256).HasMaxLength(64);
        builder.Property(d => d.Content).IsJson();
        builder.HasOne<TenderFile>().WithMany().HasForeignKey(d => d.TenderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(d => new { d.TenderId, d.Sha256 }).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}

internal static class JsonColumn
{
    /// <summary>Değiştirilmeyen, bir bütün olarak yazılan veri için jsonb sütunu.</summary>
    public static PropertyBuilder<T> IsJson<T>(this PropertyBuilder<T> property) => property.HasColumnType("jsonb").HasConversion(
        v => JsonSerializer.Serialize(v, JsonSerializerOptions.Web),
        json => JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web)!,
        new ValueComparer<T>((a, b) => ReferenceEquals(a, b), v => v == null ? 0 : v.GetHashCode(), v => v));
}

internal class TenderDataCleaner(TenderDbContext context, IFileStorage files) : ITenantDataCleaner
{
    public int Order => 5; // sözleşme ve projelerden önce

    public async Task ClearAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var keys = await context.Documents.IgnoreQueryFilters().Where(d => d.TenantId == tenantId).Select(d => d.StorageKey).ToListAsync(cancellationToken);
        await context.Tenders.IgnoreQueryFilters().Where(t => t.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken); // belgeler cascade
        foreach (var key in keys) await files.DeleteAsync(key, cancellationToken);
    }
}
