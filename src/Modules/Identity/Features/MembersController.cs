using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modules.Identity.Domain;
using Modules.Identity.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Modules.Identity.Features;

public record MemberDto(Guid UserId, string FullName, string Email, string Role);
public record PendingInvitationDto(Guid Id, string Email, string Role, DateTime ExpiresAt);
public record MembersDto(List<MemberDto> Members, List<PendingInvitationDto> Invitations);
public record InviteRequest([Required, EmailAddress, StringLength(256)] string Email, [Required] string Role);
public record ChangeRoleRequest([Required] string Role);

/// <param name="Token">Yalnız bu yanıtta döner. E-posta gönderimi yok; bağlantıyı yönetici iletir.</param>
public record InvitationCreatedDto(Guid Id, string Token, DateTime ExpiresAt);

/// <summary>Etkin firmanın kullanıcıları. AppIdentityDbContext firma filtresi taşımadığı için her sorgu firmayı açıkça süzer.</summary>
[ApiController]
[Route("api/members")]
[Authorize(Policy = Permissions.ManageUsers)]
public class MembersController(AppIdentityDbContext context, UserManager<AppUser> userManager, ICurrentTenant currentTenant) : ControllerBase
{
    private Guid TenantId => currentTenant.Id!.Value;

    [HttpGet]
    public async Task<MembersDto> List(CancellationToken ct) => new(
        await context.Memberships.AsNoTracking().Where(m => m.TenantId == TenantId).OrderBy(m => m.User.FullName)
            .Select(m => new MemberDto(m.UserId, m.User.FullName, m.User.Email!, m.Role)).ToListAsync(ct),
        await context.Invitations.AsNoTracking()
            .Where(i => i.TenantId == TenantId && i.AcceptedAt == null && i.ExpiresAt > DateTime.UtcNow).OrderBy(i => i.CreatedAt)
            .Select(i => new PendingInvitationDto(i.Id, i.Email, i.Role, i.ExpiresAt)).ToListAsync(ct));

    [HttpPost("invitations")]
    public async Task<InvitationCreatedDto> Invite(InviteRequest request, CancellationToken ct)
    {
        EnsureEditable(request.Role);
        var email = request.Email.Trim();
        var normalized = userManager.NormalizeEmail(email);
        if (await context.Memberships.AnyAsync(m => m.TenantId == TenantId && m.User.NormalizedEmail == normalized, ct))
            throw new DomainException("Kullanıcı zaten firmada.", ApplicationErrorCodes.KayitZatenVar);

        // Aynı adrese yeni davet eskisini geçersiz kılar.
        await context.Invitations.Where(i => i.TenantId == TenantId && i.AcceptedAt == null && i.Email.ToUpper() == normalized).ExecuteDeleteAsync(ct);
        var token = InvitationTokens.Create();
        var invitation = new Invitation(TenantId, email, request.Role, InvitationTokens.Hash(token));
        context.Invitations.Add(invitation);
        await context.SaveChangesAsync(ct);
        return new(invitation.Id, token, invitation.ExpiresAt);
    }

    [HttpDelete("invitations/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CancelInvitation(Guid id, CancellationToken ct)
    {
        EnsureEditable();
        await context.Invitations.Where(i => i.Id == id && i.TenantId == TenantId && i.AcceptedAt == null).ExecuteDeleteAsync(ct);
        return NoContent();
    }

    [HttpPut("{userId:guid}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeRole(Guid userId, ChangeRoleRequest request, CancellationToken ct)
    {
        EnsureEditable(request.Role);
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var member = await FindAsync(userId, ct);
        if (request.Role != Roles.Admin) await EnsureNotLastAdminAsync(member, ct);
        member.Role = request.Role;
        await context.SaveChangesAsync(ct);
        await RefreshSessionsAsync(member.User);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpDelete("{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(Guid userId, CancellationToken ct)
    {
        EnsureEditable();
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var member = await FindAsync(userId, ct);
        await EnsureNotLastAdminAsync(member, ct);
        context.Memberships.Remove(member);
        await context.SaveChangesAsync(ct);
        await RefreshSessionsAsync(member.User);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    /// <summary>Değişen damga, kullanıcının açık oturumlarını en geç SecurityStampValidatorOptions aralığında düşürür.</summary>
    private Task RefreshSessionsAsync(AppUser user) => userManager.UpdateSecurityStampAsync(user);

    private async Task<Membership> FindAsync(Guid userId, CancellationToken ct)
    {
        // Firma satırı kilitlenir: iki yönetici aynı anda birbirini çıkarıp firmayı yöneticisiz bırakamaz.
        await context.Database.ExecuteSqlAsync($"SELECT 1 FROM identity.\"Tenants\" WHERE \"Id\" = {TenantId} FOR UPDATE", ct);
        return await context.Memberships.Include(m => m.User).FirstOrDefaultAsync(m => m.UserId == userId && m.TenantId == TenantId, ct)
            ?? throw new NotFoundException(nameof(Membership), userId);
    }

    private async Task EnsureNotLastAdminAsync(Membership member, CancellationToken ct)
    {
        if (member.Role == Roles.Admin && await context.Memberships.CountAsync(m => m.TenantId == TenantId && m.Role == Roles.Admin, ct) == 1)
            throw new DomainException("Firmanın son yöneticisi çıkarılamaz.", IdentityErrorCodes.LastAdmin);
    }

    private void EnsureEditable(string? role = null)
    {
        // Demo firmasına herkes girebilir; kullanıcıları değiştirilirse demo bozulur.
        if (TenantId == WellKnownTenants.Demo) throw new ForbiddenOperationException("Demo kullanıcıları değiştirilemez.", IdentityErrorCodes.DemoReadOnly);
        if (role is not null && !Roles.All.Contains(role)) throw new DomainException("Rol geçersiz.", IdentityErrorCodes.InvalidRole);
    }
}

public static class IdentityErrorCodes
{
    public const string LastAdmin = "LAST_ADMIN";
    public const string DemoReadOnly = "DEMO_READ_ONLY";
    public const string InvalidRole = "INVALID_ROLE";
    public const string InvitationInvalid = "INVITATION_INVALID";
}
