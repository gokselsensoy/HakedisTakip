using BuildingBlocks.Application.Services;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace BuildingBlocks.Infrastructure.Services
{
    public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
    {
        public const string FullNameClaim = "full_name";

        private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

        public Guid UserId => Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
        public string? FullName => User?.FindFirstValue(FullNameClaim);
        public string? Role => User?.FindFirstValue(ClaimTypes.Role);
    }
}
