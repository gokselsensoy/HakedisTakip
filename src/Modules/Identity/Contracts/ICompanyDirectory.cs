namespace Modules.Identity.Contracts;

/// <summary>Firmanın fatura bilgileri; girilmemiş alanlar null.</summary>
public record CompanyProfile(string Name, string? TaxNumber, string? TaxOffice, string? Address, string? District, string? City);

/// <summary>Diğer modüllerin firma bilgisine tek erişim yolu. Yalnız geçerli firmayı verir.</summary>
public interface ICompanyDirectory
{
    Task<CompanyProfile?> FindCurrentAsync(CancellationToken cancellationToken = default);
}
