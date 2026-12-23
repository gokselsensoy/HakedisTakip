using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Persistence;
using Hangfire;
using Microsoft.Extensions.Options;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Modules.Takeoff.Persistence;
using Modules.Tender.Persistence;
using WebApi.Demo;
using WebApi.Services;

namespace WebApi.Startup
{
    public static class BackgroundJobs
    {
        private const string DemoResetJob = "demo-reset";

        public static void Schedule(IServiceProvider services)
        {
            var jobs = services.GetRequiredService<IRecurringJobManager>();

            jobs.AddOrUpdate<OutboxJob<ProgressPaymentDbContext>>("outbox-progress-payment", job => job.RunAsync(CancellationToken.None), "*/15 * * * * *");
            jobs.AddOrUpdate<OutboxJob<TakeoffDbContext>>("outbox-takeoff", job => job.RunAsync(CancellationToken.None), "*/15 * * * * *");
            jobs.AddOrUpdate<OutboxJob<TenderDbContext>>("outbox-tender", job => job.RunAsync(CancellationToken.None), "*/15 * * * * *");

            var istanbul = new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul") };
            jobs.AddOrUpdate<VadeBildirimi>("vade-bildirimi", b => b.GonderAsync(CancellationToken.None), "0 8 * * *", istanbul);

            var demo = services.GetRequiredService<IOptions<DemoOptions>>().Value;
            if (demo is { Enabled: true, NightlyReset: true })
                jobs.AddOrUpdate<DemoDataSeeder>(DemoResetJob, seeder => seeder.ResetAsync(CancellationToken.None), "0 3 * * *", istanbul);
            else
                jobs.RemoveIfExists(DemoResetJob); // ayar sonradan kapatıldıysa eski kayıt veri silmeye devam etmesin
        }
    }

    [AutomaticRetry(Attempts = 0)] // tekrar deneme outbox satırında tutulur
    public class OutboxJob<TContext>(OutboxProcessor<TContext> processor) where TContext : ModuleDbContext
    {
        public Task RunAsync(CancellationToken cancellationToken) => processor.ProcessAsync(cancellationToken);
    }
}
