using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Identity.Persistence;
using Modules.ProgressPayment.Application.Features.Odemeler;
using Modules.ProgressPayment.Application.Services;
using WebApi.Hubs;

namespace WebApi.Services
{
    public record VadeBildirimiMesaji(int GecikenSayisi, decimal GecikenTutar, int YaklasanSayisi, decimal YaklasanTutar);

    /// <summary>Her sabah, vadesi geçen veya bir hafta içinde dolacak ödemesi olan firmaların bağlı kullanıcılarına özet gönderir.</summary>
    public class VadeBildirimi(IServiceScopeFactory scopes, ILogger<VadeBildirimi> logger)
    {
        public const int YaklasanGun = 7;

        public async Task GonderAsync(CancellationToken cancellationToken)
        {
            List<Guid> firmalar;
            await using (var scope = scopes.CreateAsyncScope())
                firmalar = await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Tenants.Select(t => t.Id).ToListAsync(cancellationToken);

            foreach (var firma in firmalar)
            {
                try
                {
                    // Firma filtresi scope'a bağlıdır: her firma kendi scope'unda okunur.
                    await using var scope = scopes.CreateAsyncScope();
                    scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Use(firma);
                    var satirlar = (await scope.ServiceProvider.GetRequiredService<ISender>().Send(new GetOdemeRaporuQuery(), cancellationToken))
                        .Hakedisler.Select(h => h.Ozet).Where(o => o.Kalan > 0).ToList();
                    var sinir = TurkiyeSaati.Bugun.AddDays(YaklasanGun);
                    var geciken = satirlar.Where(o => o.GecikmeGunu > 0).ToList();
                    var yaklasan = satirlar.Where(o => o.GecikmeGunu == 0 && o.SonGun <= sinir).ToList();
                    if (geciken.Count + yaklasan.Count == 0) continue;

                    await scope.ServiceProvider.GetRequiredService<INotificationService>().SendNotificationToGroupAsync(
                        NotificationHub.TenantGroup(firma), "OdemeVadesi",
                        new VadeBildirimiMesaji(geciken.Count, geciken.Sum(o => o.Kalan), yaklasan.Count, yaklasan.Sum(o => o.Kalan)));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Vade bildirimi gönderilemedi: firma {TenantId}", firma); // diğer firmalar beklemesin
                }
            }
        }
    }
}
