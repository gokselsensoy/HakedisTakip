using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using MediatR;
using Modules.ProgressPayment.Contracts;
using WebApi.Hubs;

namespace WebApi.Services
{
    /// <summary>Onaylanan hakedişi firmanın bağlı kullanıcılarına bildirir. Tekrar çağrılması zararsızdır.</summary>
    public class PaymentApprovedNotifier(INotificationService notifications, ICurrentTenant tenant)
        : INotificationHandler<PaymentApprovedIntegrationEvent>
    {
        public Task Handle(PaymentApprovedIntegrationEvent notification, CancellationToken cancellationToken) =>
            notifications.SendNotificationToGroupAsync(
                NotificationHub.TenantGroup(tenant.Id!.Value), "HakedisOnaylandi", notification);
    }
}
