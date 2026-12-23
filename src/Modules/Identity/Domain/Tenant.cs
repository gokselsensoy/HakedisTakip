using Microsoft.AspNetCore.Identity;

namespace Modules.Identity.Domain;

/// <summary>Platformu kullanan firma. Bütün iş verisi bir firmaya aittir.</summary>
public class Tenant
{
    public const int NameMaxLength = 250;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private Tenant() { }

    public Tenant(Guid id, string name)
    {
        Id = id;
        Name = name.Trim();
        CreatedAt = DateTime.UtcNow;
    }
}

public class AppUser : IdentityUser<Guid>
{
    public const int FullNameMaxLength = 150;

    /// <summary>
    /// Etkin (son çalışılan) firma. Yetki vermez; yetkiyi bu firmadaki <see cref="Membership"/> kaydı verir.
    /// </summary>
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; private set; } = null!;
    public string FullName { get; set; } = null!;
}
