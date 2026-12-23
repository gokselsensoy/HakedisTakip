using MediatR;
using Microsoft.Extensions.Logging;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Domain.Repositories;
using Modules.Takeoff.Contracts;

namespace Modules.ProgressPayment.Application.Features.IsDegisiklikleri;

/// <summary>
/// Onaylanan model revizyonunun poz farklarından iş değişikliği taslağı açar. Sözleşmede olmayan poz, yeni birim fiyat satırı olur.
/// Taslağı kullanıcı inceler; iş artışı sınırı aşılıyorsa listede uyarı görünür ve onaylanamaz.
/// </summary>
public class MetrajRevizyonuOnaylandiHandler(
    ISender sender, ISozlesmeRepository sozlesmeler, IIsDegisikligiRepository degisiklikler, ILogger<MetrajRevizyonuOnaylandiHandler> logger)
    : INotificationHandler<TakeoffRevisionApprovedIntegrationEvent>
{
    public async Task Handle(TakeoffRevisionApprovedIntegrationEvent e, CancellationToken cancellationToken)
    {
        var kaynak = $"takeoff:{e.RevisionId}";
        if (await degisiklikler.KaynakVarMiAsync(kaynak, cancellationToken)) return; // olay ikinci kez geldi

        var sozlesme = await sozlesmeler.BulAsync(e.ContractId, cancellationToken);
        var pozlar = sozlesme.Kalemler.Select(k => k.PozNo).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // Sözleşmede hiç olmayan poz eksiltilemez.
        var (satirlar, atlanan) = (e.Changes.Where(c => c.QuantityChange > 0 || pozlar.Contains(c.PozCode)).ToList(),
            e.Changes.Where(c => c.QuantityChange < 0 && !pozlar.Contains(c.PozCode)).Select(c => c.PozCode).ToList());
        if (atlanan.Count > 0)
            logger.LogWarning("Sözleşmede olmayan pozlardaki azalma taslağa alınmadı: {Pozlar}", string.Join(", ", atlanan));
        if (satirlar.Count == 0) return;

        var not = atlanan.Count > 0 ? $" Sözleşmede olmadığı için alınmayan azalmalar: {string.Join(", ", atlanan)}." : "";
        var gerekce = $"IFC model revizyonu — {e.Description}.{not}";
        await sender.Send(new CreateIsDegisikligiCommand(e.ContractId, e.ApprovedOn, gerekce.Length > 1000 ? gerekce[..1000] : gerekce,
            satirlar.Select(c => new IsDegisikligiSatirGirdisi(c.PozCode, c.Description, c.Unit, c.QuantityChange, c.UnitPrice)).ToList(), kaynak), cancellationToken);
    }
}
