using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Catalog.Domain;

namespace Modules.Catalog.Persistence;

public class CatalogDbContext(DbContextOptions<CatalogDbContext> options, IPublisher publisher, ICurrentTenant currentTenant)
    : ModuleDbContext(options, publisher, currentTenant)
{
    public const string SchemaName = "catalog";
    public override string Schema => SchemaName;

    public DbSet<UnitPriceBook> Books => Set<UnitPriceBook>();
    public DbSet<MeasurementRuleProfile> MeasurementProfiles => Set<MeasurementRuleProfile>();

    /// <summary>TenantId taşımaz; firma filtresinin uygulanması için her zaman Books ile birleştirilerek okunur.</summary>
    internal DbSet<UnitPriceItem> Items => Set<UnitPriceItem>();
}

internal class UnitPriceBookConfiguration : IEntityTypeConfiguration<UnitPriceBook>
{
    public void Configure(EntityTypeBuilder<UnitPriceBook> builder)
    {
        builder.ToTable("UnitPriceBooks");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Name).HasMaxLength(UnitPriceBook.NameMaxLength);
        builder.HasMany(b => b.Items).WithOne().HasForeignKey(i => i.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(b => new { b.TenantId, b.Name }).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}

internal class MeasurementRuleProfileConfiguration : IEntityTypeConfiguration<MeasurementRuleProfile>
{
    public void Configure(EntityTypeBuilder<MeasurementRuleProfile> builder)
    {
        builder.ToTable("MeasurementRuleProfiles");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(MeasurementRuleProfile.NameMaxLength);
        builder.Property(p => p.Source).HasMaxLength(MeasurementRuleProfile.SourceMaxLength);
        foreach (var property in builder.Metadata.GetProperties().Where(p => p.ClrType == typeof(decimal)))
        {
            property.SetPrecision(9);
            property.SetScale(3);
        }
        builder.HasIndex(p => p.TenantId).IsUnique().HasFilter("\"IsDeleted\" = false"); // firma başına tek profil
    }
}

internal class UnitPriceItemConfiguration : IEntityTypeConfiguration<UnitPriceItem>
{
    public void Configure(EntityTypeBuilder<UnitPriceItem> builder)
    {
        builder.ToTable("UnitPriceItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.PozCode).HasMaxLength(SharedKernel.PozCode.MaxLength);
        builder.Property(i => i.Description).HasMaxLength(UnitPriceItem.DescriptionMaxLength);
        builder.Property(i => i.Unit).HasMaxLength(UnitPriceItem.UnitMaxLength);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.HasIndex(i => new { i.BookId, i.PozCode }).IsUnique();
        builder.HasIndex(i => i.PozCode);
    }
}

internal class CatalogDataCleaner(CatalogDbContext context) : ITenantDataCleaner
{
    public int Order => 30;

    public async Task ClearAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await context.MeasurementProfiles.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await context.Books.IgnoreQueryFilters().Where(b => b.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
    }
}
