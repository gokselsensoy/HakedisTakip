using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Modules.Takeoff.Processing;

/// <summary>Yeni yükleme olduğunda arka plan servisini bekletmeden uyandırır.</summary>
public class RevisionQueueSignal
{
    private readonly SemaphoreSlim _signal = new(0, 1);

    public void Notify()
    {
        try { _signal.Release(); }
        catch (SemaphoreFullException) { /* zaten uyandırılmış */ }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => _signal.WaitAsync(timeout, cancellationToken);
}

/// <summary>
/// Yüklenen modelleri tek tek okur (büyük model yüzlerce MB bellek ister). Hangfire yerine kendi döngüsü vardır:
/// sıra veritabanında durur ve yükleme yapıldığı anda başlar.
/// </summary>
internal class RevisionProcessingService(
    RevisionProcessor processor, RevisionQueueSignal signal, IConfiguration configuration, ILogger<RevisionProcessingService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30); // başka bir kopyanın yüklediği dosya için

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Takeoff:ProcessingEnabled", true)) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await processor.ProcessNextAsync(stoppingToken)) { }
                await signal.WaitAsync(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Model okuma sırası işlenemedi; yeniden denenecek");
                await Task.Delay(PollInterval, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }
}
