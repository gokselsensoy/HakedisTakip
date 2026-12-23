using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modules.Identity.Contracts;
using Modules.Identity.Domain;
using Modules.Identity.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Modules.Identity.Features;

internal class CompanyDirectory(AppIdentityDbContext context, ICurrentTenant tenant) : ICompanyDirectory
{
    public Task<CompanyProfile?> FindCurrentAsync(CancellationToken cancellationToken = default) =>
        context.Tenants.AsNoTracking().Where(t => t.Id == tenant.Id)
            .Select(t => new CompanyProfile(t.Name, t.TaxNumber, t.TaxOffice, t.Address, t.District, t.City))
            .FirstOrDefaultAsync(cancellationToken);
}

public record UpdateCompanyRequest(
    [RegularExpression(@"^\d{10,11}$", ErrorMessage = "Vergi no 10, TCKN 11 haneli olmalıdır.")] string? TaxNumber,
    [StringLength(Tenant.TaxOfficeMaxLength)] string? TaxOffice,
    [StringLength(Tenant.AddressMaxLength)] string? Address,
    [StringLength(Tenant.PlaceMaxLength)] string? District,
    [StringLength(Tenant.PlaceMaxLength)] string? City);

/// <summary>Etkin firmanın fatura bilgileri; e-fatura taslağında alıcı olarak kullanılır.</summary>
[ApiController]
[Route("api/company")]
[Authorize]
public class CompanyController(AppIdentityDbContext context, ICompanyDirectory companies, ICurrentTenant currentTenant) : ControllerBase
{
    [HttpGet]
    public Task<CompanyProfile?> Get(CancellationToken ct) => companies.FindCurrentAsync(ct);

    [HttpPut]
    [Authorize(Policy = Permissions.ManageUsers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(UpdateCompanyRequest request, CancellationToken ct)
    {
        if (currentTenant.Id == WellKnownTenants.Demo)
            throw new ForbiddenOperationException("Demo firması değiştirilemez.", IdentityErrorCodes.DemoReadOnly);
        var tenant = await context.Tenants.SingleAsync(t => t.Id == currentTenant.Id, ct);
        tenant.UpdateInvoiceDetails(request.TaxNumber, request.TaxOffice, request.Address, request.District, request.City);
        await context.SaveChangesAsync(ct);
        return NoContent();
    }
}
