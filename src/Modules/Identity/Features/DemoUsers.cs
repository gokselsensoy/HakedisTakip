using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Modules.Identity.Domain;
using Modules.Identity.Persistence;

namespace Modules.Identity.Features;

/// <summary>Demo firması ve her rolden bir kullanıcı. Parolaları yoktur; yalnız demo girişiyle kullanılabilirler.</summary>
public class DemoUsers(AppIdentityDbContext context, UserManager<AppUser> userManager)
{
    private static readonly (string Role, string FullName)[] Users =
    [
        (Roles.Admin, "Demo Yönetici"),
        (Roles.ProjectManager, "Demo Proje Müdürü"),
        (Roles.TechnicalOffice, "Demo Teknik Ofis"),
        (Roles.Site, "Demo Saha Mühendisi"),
        (Roles.Finance, "Demo Finans"),
    ];

    public static string EmailFor(string role) => $"{role.ToLowerInvariant()}@demo.invalid";

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        if (!await context.Tenants.AnyAsync(t => t.Id == WellKnownTenants.Demo, cancellationToken))
        {
            context.Tenants.Add(new Tenant(WellKnownTenants.Demo, "Demo İnşaat A.Ş."));
            await context.SaveChangesAsync(cancellationToken);
        }

        foreach (var (role, fullName) in Users)
        {
            if (await userManager.FindByEmailAsync(EmailFor(role)) is not null) continue;

            var user = new AppUser
            {
                Id = Guid.NewGuid(), TenantId = WellKnownTenants.Demo, FullName = fullName,
                UserName = EmailFor(role), Email = EmailFor(role)
            };
            Ensure(await userManager.CreateAsync(user));
            context.Memberships.Add(new Membership(user.Id, WellKnownTenants.Demo, role));
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Demo kullanıcısı oluşturulamadı: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
