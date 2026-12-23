using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Modules.Identity.Domain;
using Modules.Identity.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Modules.Identity.Features;

public record InspectInvitationRequest([Required] string Token);
public record InvitationInfoDto(string CompanyName, string Email, string Role, bool HasAccount);

/// <param name="Password">Hesabı olan kullanıcı mevcut parolasını, olmayan yeni parolasını yazar.</param>
public record AcceptInvitationRequest([Required] string Token, [StringLength(AppUser.FullNameMaxLength)] string? FullName, [Required] string Password);

/// <summary>Davetin kabulü. Token adres satırında değil gövdede gelir; istek loglarına düşmez.</summary>
[ApiController]
[Route("api/auth/invitation")]
[AllowAnonymous]
[EnableRateLimiting(AuthController.RateLimitPolicy)]
public class InvitationsController(AppIdentityDbContext context, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager) : ControllerBase
{
    [HttpPost("inspect")]
    public async Task<InvitationInfoDto> Inspect(InspectInvitationRequest request, CancellationToken ct)
    {
        var invitation = await FindAsync(request.Token, ct);
        return new(invitation.Tenant.Name, invitation.Email, invitation.Role, await userManager.FindByEmailAsync(invitation.Email) is not null);
    }

    [HttpPost("accept")]
    public async Task<IActionResult> Accept(AcceptInvitationRequest request, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        // Aynı davet aynı anda iki kez kabul edilemesin.
        await context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM identity.\"Invitations\" WHERE \"TokenHash\" = {InvitationTokens.Hash(request.Token)} FOR UPDATE", ct);
        var invitation = await FindAsync(request.Token, ct);

        var user = await userManager.FindByEmailAsync(invitation.Email);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(request.FullName))
                throw new FluentValidation.ValidationException([new("FullName", "Ad soyad zorunludur.")]);
            user = new AppUser { Id = Guid.NewGuid(), TenantId = invitation.TenantId, FullName = request.FullName.Trim(), UserName = invitation.Email, Email = invitation.Email };
            AuthController.Ensure(await userManager.CreateAsync(user, request.Password));
        }
        else
        {
            var check = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
            if (!check.Succeeded)
            {
                await transaction.CommitAsync(ct); // hatalı deneme sayacı geri alınmasın
                throw new AuthenticationFailedException(ErrorCodes.InvalidCredentials);
            }
            user.TenantId = invitation.TenantId;
            AuthController.Ensure(await userManager.UpdateAsync(user));
        }

        if (!await context.Memberships.AnyAsync(m => m.UserId == user.Id && m.TenantId == invitation.TenantId, ct))
            context.Memberships.Add(new Membership(user.Id, invitation.TenantId, invitation.Role));
        invitation.Accept();
        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await signInManager.SignInAsync(user, isPersistent: true);
        return NoContent();
    }

    private async Task<Invitation> FindAsync(string token, CancellationToken ct)
    {
        var hash = InvitationTokens.Hash(token);
        return await context.Invitations.Include(i => i.Tenant)
                .FirstOrDefaultAsync(i => i.TokenHash == hash && i.AcceptedAt == null && i.ExpiresAt > DateTime.UtcNow, ct)
            ?? throw new DomainException("Davet geçersiz veya süresi dolmuş.", IdentityErrorCodes.InvitationInvalid);
    }
}
