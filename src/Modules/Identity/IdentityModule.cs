using BuildingBlocks.Application.Security;
using BuildingBlocks.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Modules.Identity.Contracts;
using Modules.Identity.Domain;
using Modules.Identity.Features;
using Modules.Identity.Persistence;
using System.Security.Claims;

using BuildingBlocks.Infrastructure.Services;

namespace Modules.Identity;

public class IdentityModuleOptions
{
    public const string Section = "Identity";

    /// <summary>Yeni firma kaydı açık mı? E-posta doğrulaması olmadığı için üretimde varsayılan kapalı.</summary>
    public bool RegistrationEnabled { get; set; }

    /// <summary>Parolasız demo girişi. Yalnız demo firmasının kullanıcılarına uygulanır.</summary>
    public bool DemoLoginEnabled { get; set; }
}

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<IdentityModuleOptions>(configuration.GetSection(IdentityModuleOptions.Section));
        services.AddDbContext<AppIdentityDbContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("DefaultConnection"),
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AppIdentityDbContext.SchemaName)));

        services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Uzunluk, karakter çeşidi zorunluluğundan daha etkilidir (NIST SP 800-63B).
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<AppIdentityDbContext>()
            .AddErrorDescriber<TurkishIdentityErrorDescriber>()
            .AddClaimsPrincipalFactory<TenantClaimsPrincipalFactory>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "hakedis.auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            // API ile arayüz aynı origin'dedir; Strict, başka siteden tetiklenen istekte çerezi göndermez (CSRF).
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(12);
            options.SlidingExpiration = true;
        });

        // Rolü değişen veya firmadan çıkarılan kullanıcının eski yetkisi en fazla bu kadar sürer (varsayılan 30 dakika).
        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(1);
            // Oturum açıldığı firmada kalır: kullanıcı başka bir cihazda firma değiştirirse bu oturum sessizce o firmaya geçmez.
            // Eski rolü korumak güvenlidir, çünkü rol değişikliği ve üyelikten çıkarma damgayı değiştirip oturumu düşürür.
            options.OnRefreshingPrincipal = context =>
            {
                context.NewPrincipal = context.CurrentPrincipal;
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization(options =>
        {
            // Güvenli varsayılan: [Authorize] konması unutulan endpoint herkese açık kalmaz.
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            foreach (var (permission, roles) in Permissions.RolesByPermission)
                options.AddPolicy(permission, policy => policy.RequireRole(roles));
        });

        services.AddScoped<DemoUsers>();
        services.AddScoped<ICompanyDirectory, CompanyDirectory>();
        return services;
    }
}

internal class TenantClaimsPrincipalFactory(
    AppIdentityDbContext context, UserManager<AppUser> userManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser>(userManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(CurrentUserService.FullNameClaim, user.FullName));
        // Üyeliği kalmamış kullanıcı firmasız ve rolsüz bir oturum alır: hiçbir veriyi göremez.
        var membership = await context.Memberships.AsNoTracking()
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.TenantId == user.TenantId);
        if (membership is not null)
        {
            identity.AddClaim(new Claim(CurrentTenant.ClaimType, membership.TenantId.ToString()));
            identity.AddClaim(new Claim(ClaimTypes.Role, membership.Role));
        }
        return identity;
    }
}
