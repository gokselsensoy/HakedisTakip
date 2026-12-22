using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Tenancy;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Modules.Identity.Domain;
using Modules.Identity.Persistence;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Modules.Identity.Features;

public record LoginRequest([Required] string Email, [Required] string Password);

public record DemoLoginRequest([Required] string Role);

public record RegisterRequest(
    [Required, StringLength(Tenant.NameMaxLength)] string CompanyName,
    [Required, StringLength(AppUser.FullNameMaxLength)] string FullName,
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record AuthOptionsDto(bool RegistrationEnabled, bool DemoLoginEnabled);

public record CurrentUserDto(Guid Id, string FullName, string Email, string Role, string CompanyName, bool IsDemo, string[] Permissions);

/// <summary>
/// Oturum işlemleri. Bilerek MediatR'dan geçmez: pipeline istekleri loglar, parola loga düşmemelidir.
/// </summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicy)]
public class AuthController(
    AppIdentityDbContext context,
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IOptions<IdentityModuleOptions> options) : ControllerBase
{
    public const string RateLimitPolicy = "auth";

    [HttpGet("options")]
    [AllowAnonymous]
    [DisableRateLimiting]
    public AuthOptionsDto GetOptions() => new(options.Value.RegistrationEnabled, options.Value.DemoLoginEnabled);

    [HttpGet("me")]
    [DisableRateLimiting]
    public async Task<CurrentUserDto> Me(CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await context.Users.AsNoTracking().Include(u => u.Tenant).FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new AuthenticationFailedException(ErrorCodes.Unauthorized);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        return new(user.Id, user.FullName, user.Email!, role, user.Tenant.Name,
            user.TenantId == WellKnownTenants.Demo, Permissions.ForRole(role));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        // Kullanıcı yok / parola yanlış / hesap kilitli ayrımı bilerek dışarı verilmez.
        var result = await signInManager.PasswordSignInAsync(
            request.Email.Trim(), request.Password, isPersistent: true, lockoutOnFailure: true);
        return result.Succeeded ? NoContent() : throw new AuthenticationFailedException(ErrorCodes.InvalidCredentials);
    }

    /// <summary>Demo firmasına seçilen rolle parolasız giriş.</summary>
    [HttpPost("demo")]
    [AllowAnonymous]
    public async Task<IActionResult> DemoLogin(DemoLoginRequest request)
    {
        if (!options.Value.DemoLoginEnabled || !Roles.All.Contains(request.Role))
            return NotFound();

        var user = await userManager.FindByEmailAsync(DemoUsers.EmailFor(request.Role));
        if (user is null || user.TenantId != WellKnownTenants.Demo)
            return NotFound();

        await signInManager.SignInAsync(user, isPersistent: false);
        return NoContent();
    }

    /// <summary>Yeni firma ve ilk yönetici kullanıcısını oluşturur.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        if (!options.Value.RegistrationEnabled)
            return NotFound();

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var tenant = new Tenant(Guid.NewGuid(), request.CompanyName);
        context.Tenants.Add(tenant);

        var email = request.Email.Trim();
        var user = new AppUser { Id = Guid.NewGuid(), TenantId = tenant.Id, FullName = request.FullName.Trim(), UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, request.Password);
        if (result.Succeeded)
            result = await userManager.AddToRoleAsync(user, Roles.Admin);
        if (!result.Succeeded)
            throw new FluentValidation.ValidationException(result.Errors
                .DistinctBy(e => e.Code)
                .Select(e => new ValidationFailure(e.Code.StartsWith("Password") ? "Password" : "Email", e.Description)));

        await transaction.CommitAsync(ct);
        await signInManager.SignInAsync(user, isPersistent: true);
        return NoContent();
    }

    [HttpPost("logout")]
    [DisableRateLimiting]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
}
