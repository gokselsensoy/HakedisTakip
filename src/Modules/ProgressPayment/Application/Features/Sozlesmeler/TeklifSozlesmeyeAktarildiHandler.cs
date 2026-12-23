using MediatR;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Repositories;
using Modules.Tender.Contracts;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler;

/// <summary>Kazanılan teklifin kalemlerini taslak sözleşmeye ekler. Sözleşmeyi kullanıcı inceleyip aktifleştirir.</summary>
public class TeklifSozlesmeyeAktarildiHandler(ISender sender, ISozlesmeRepository sozlesmeler) : INotificationHandler<TenderPricedIntegrationEvent>
{
    public async Task Handle(TenderPricedIntegrationEvent e, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(e.ContractId, cancellationToken);
        if (sozlesme.Kalemler.Count > 0) return; // olay ikinci kez geldi
        await sender.Send(new EkleSozlesmeKalemleriCommand(e.ContractId,
            e.Items.Select(i => new YeniKalemDto(i.Code, i.Name, i.Unit, i.Quantity, i.UnitPrice)).ToList()), cancellationToken);
    }
}
