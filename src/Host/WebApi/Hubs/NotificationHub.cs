using BuildingBlocks.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace WebApi.Hubs
{
    /// <summary>
    /// İstemciler gruplara kendileri katılamaz: kullanıcı ve firma grubu oturumdaki claim'lerden belirlenir,
    /// böylece bir firmanın bildirimi başka firmaya ulaşmaz.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        public static string TenantGroup(Guid tenantId) => $"tenant:{tenantId}";

        public override async Task OnConnectedAsync()
        {
            if (Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } userId)
                await Groups.AddToGroupAsync(Context.ConnectionId, userId);

            if (Guid.TryParse(Context.User?.FindFirstValue(CurrentTenant.ClaimType), out var tenantId))
                await Groups.AddToGroupAsync(Context.ConnectionId, TenantGroup(tenantId));

            await base.OnConnectedAsync();
        }
    }
}
