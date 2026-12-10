using Application.Abstractions.Services;
using Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Hakedisler.EventHandlers
{
    /// <summary>Hakediş onaylandığında bağlı istemcilere (ör. muhasebe ekranı) SignalR ile haber verir.</summary>
    public class HakedisOnaylandiBildirimHandler : INotificationHandler<HakedisOnaylandiDomainEvent>
    {
        private readonly INotificationService _notificationService;
        private readonly ILogger<HakedisOnaylandiBildirimHandler> _logger;

        public HakedisOnaylandiBildirimHandler(
            INotificationService notificationService,
            ILogger<HakedisOnaylandiBildirimHandler> logger)
        {
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task Handle(HakedisOnaylandiDomainEvent notification, CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Hakediş onaylandı. HakedisId: {HakedisId}, DonemNo: {DonemNo}, Net: {Net}",
                notification.HakedisId, notification.DonemNo, notification.NetOdenecekTutar);

            await _notificationService.SendNotificationToGroupAsync(
                $"sozlesme:{notification.SozlesmeId}",
                "HakedisOnaylandi",
                notification);
        }
    }
}
