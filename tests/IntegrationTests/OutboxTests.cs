using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Modules.ProgressPayment.Contracts;
using Modules.ProgressPayment.Infrastructure.Persistence;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class OutboxTests(PlatformFixture platform)
{
    private async Task ProcessAsync()
    {
        await using var scope = platform.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OutboxProcessor<ProgressPaymentDbContext>>().ProcessAsync();
    }

    private (string Target, PaymentApprovedIntegrationEvent Event)[] SentFor(Guid payment) => platform.Notifications.Sent
        .Where(n => n.Payload is PaymentApprovedIntegrationEvent e && e.PaymentId == payment)
        .Select(n => (n.Target, (PaymentApprovedIntegrationEvent)n.Payload)).ToArray();

    [Fact]
    public async Task Onay_bildirimi_committen_sonra_bir_kez_ve_yalniz_kendi_firmasina_gider()
    {
        var client = await platform.RegisterCompanyAsync("Outbox A.Ş.");
        var s = await client.CreateScenarioAsync();
        await client.PostAsync($"/api/hakedisler/{s.Payment}/onaya-gonder");
        await client.PostAsync($"/api/hakedisler/{s.Payment}/onayla");
        Assert.Empty(SentFor(s.Payment)); // istek içinde değil, outbox'tan

        await ProcessAsync();
        await ProcessAsync();

        var (target, e) = Assert.Single(SentFor(s.Payment));
        var tenant = await platform.ScalarAsync<Guid>($"SELECT \"TenantId\" FROM progress_payment.\"Hakedisler\" WHERE \"Id\" = '{s.Payment}'");
        Assert.Equal($"tenant:{tenant}", target);
        // 100.000 + KDV 20.000 − tevkifat 8.000 − teminat 5.000
        Assert.Equal(107_000m, e.NetPayable);
    }

    [Fact]
    public async Task Islenemeyen_mesaj_kaybolmaz_ve_digerlerini_engellemez()
    {
        var id = Guid.NewGuid();
        await using (var scope = platform.App.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ProgressPaymentDbContext>();
            var message = OutboxMessage.From(new UnknownEvent(id), Guid.NewGuid());
            context.Add(message);
            await context.SaveChangesAsync();
        }

        await ProcessAsync();

        Assert.Equal(1, await platform.ScalarAsync<int>($"SELECT \"Attempts\" FROM progress_payment.\"OutboxMessages\" WHERE \"Id\" = '{id}' AND \"ProcessedAt\" IS NULL AND \"NextAttemptAt\" > now()"));
    }

    private record UnknownEvent(Guid EventId) : BuildingBlocks.Application.Messaging.IIntegrationEvent;
}
