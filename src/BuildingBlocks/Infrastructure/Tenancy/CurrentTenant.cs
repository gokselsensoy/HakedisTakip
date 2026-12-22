using BuildingBlocks.Application.Tenancy;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace BuildingBlocks.Infrastructure.Tenancy
{
    public class CurrentTenant(IHttpContextAccessor httpContextAccessor) : ICurrentTenant
    {
        /// <summary>Firma yalnız sunucunun imzaladığı oturum çerezinden okunur; header veya query'den asla alınmaz.</summary>
        public const string ClaimType = "tenant_id";

        private Guid? _fixedId;

        public Guid? Id => _fixedId
            ?? (Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimType), out var id) ? id : null);

        public void Use(Guid tenantId)
        {
            if (httpContextAccessor.HttpContext is not null)
                throw new InvalidOperationException("Firma, HTTP isteği içinde elle değiştirilemez.");
            _fixedId = tenantId;
        }
    }
}
