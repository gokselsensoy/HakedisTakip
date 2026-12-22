using BuildingBlocks.Application.Messaging;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirKumulatifMiktarlar
{
    /// <summary>
    /// Hakediş kalemlerine kümülatif (işin başından bu dönem sonuna kadar toplam) miktarları girer.
    /// Sadece gönderilen kalemler güncellenir.
    /// </summary>
    public record GirKumulatifMiktarlarCommand : ICommand<Unit>
    {
        /// <summary>Route'tan doldurulur.</summary>
        public Guid HakedisId { get; init; }
        public List<KalemMiktari> Kalemler { get; init; } = new();

        public record KalemMiktari(Guid HakedisKalemiId, decimal KumulatifMiktar);
    }
}
