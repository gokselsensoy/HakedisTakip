using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Modules.Identity.Domain;

namespace Modules.Identity.Persistence;

/// <summary>Firma filtresi taşımaz: giriş anında kullanıcının firması henüz bilinmiyordur.</summary>
public class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public const string SchemaName = "identity";

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Invitation> Invitations => Set<Invitation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(SchemaName);

        builder.Entity<Tenant>(t =>
        {
            t.ToTable("Tenants");
            t.Property(x => x.Id).ValueGeneratedNever();
            t.Property(x => x.Name).HasMaxLength(Tenant.NameMaxLength);
            t.Property(x => x.TaxNumber).HasMaxLength(11);
            t.Property(x => x.TaxOffice).HasMaxLength(Tenant.TaxOfficeMaxLength);
            t.Property(x => x.Address).HasMaxLength(Tenant.AddressMaxLength);
            t.Property(x => x.District).HasMaxLength(Tenant.PlaceMaxLength);
            t.Property(x => x.City).HasMaxLength(Tenant.PlaceMaxLength);
        });

        builder.Entity<AppUser>(u =>
        {
            u.ToTable("Users");
            u.Property(x => x.FullName).HasMaxLength(AppUser.FullNameMaxLength);
            u.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Membership>(m =>
        {
            m.ToTable("Memberships");
            m.HasKey(x => new { x.UserId, x.TenantId });
            m.Property(x => x.Role).HasMaxLength(50);
            m.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            m.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Invitation>(i =>
        {
            i.ToTable("Invitations");
            i.Property(x => x.Id).ValueGeneratedNever();
            i.Property(x => x.Email).HasMaxLength(256);
            i.Property(x => x.Role).HasMaxLength(50);
            i.Property(x => x.TokenHash).HasMaxLength(64).IsFixedLength();
            i.HasIndex(x => x.TokenHash).IsUnique();
            i.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        // Rol tabloları Identity altyapısından gelir; rol artık üyelikte tutulduğu için kullanılmaz.
        builder.Entity<IdentityRole<Guid>>(r =>
        {
            r.ToTable("Roles");
            r.HasData(BuildingBlocks.Application.Security.Roles.All.Select((name, i) => new IdentityRole<Guid>
            {
                Id = Guid.Parse($"00000000-0000-0000-0000-0000000005{i + 1:00}"),
                Name = name,
                NormalizedName = name.ToUpperInvariant(),
                ConcurrencyStamp = name
            }));
        });
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
    }
}
