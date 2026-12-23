namespace Modules.Identity.Domain;

/// <summary>Kullanıcının bir firmadaki yeri. Rol kullanıcıya değil üyeliğe aittir: aynı kişi iki firmada farklı rolde olabilir.</summary>
public class Membership
{
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public string Role { get; set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public AppUser User { get; private set; } = null!;
    public Tenant Tenant { get; private set; } = null!;

    private Membership() { }

    public Membership(Guid userId, Guid tenantId, string role)
    {
        UserId = userId;
        TenantId = tenantId;
        Role = role;
        CreatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Tek kullanımlık davet. Veritabanında bağlantının kendisi değil özeti durur; veritabanını okuyan biri daveti kullanamaz.
/// </summary>
public class Invitation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Email { get; private set; } = null!;
    public string Role { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }

    public Tenant Tenant { get; private set; } = null!;

    private Invitation() { }

    public Invitation(Guid tenantId, string email, string role, string tokenHash)
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        Email = email;
        Role = role;
        TokenHash = tokenHash;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = CreatedAt + Lifetime;
    }

    public void Accept() => AcceptedAt = DateTime.UtcNow;
}
