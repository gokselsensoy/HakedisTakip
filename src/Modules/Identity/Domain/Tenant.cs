using Microsoft.AspNetCore.Identity;

namespace Modules.Identity.Domain;

/// <summary>Platformu kullanan firma. Bütün iş verisi bir firmaya aittir.</summary>
public class Tenant
{
    public const int NameMaxLength = 250;
    public const int TaxOfficeMaxLength = 100;
    public const int AddressMaxLength = 300;
    public const int PlaceMaxLength = 60;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    // Fatura bilgileri; girilmeden de çalışılabilir.
    public string? TaxNumber { get; private set; }
    public string? TaxOffice { get; private set; }
    public string? Address { get; private set; }
    public string? District { get; private set; }
    public string? City { get; private set; }

    private Tenant() { }

    public Tenant(Guid id, string name)
    {
        Id = id;
        Name = name.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateInvoiceDetails(string? taxNumber, string? taxOffice, string? address, string? district, string? city)
    {
        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        TaxNumber = Clean(taxNumber);
        TaxOffice = Clean(taxOffice);
        Address = Clean(address);
        District = Clean(district);
        City = Clean(city);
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
