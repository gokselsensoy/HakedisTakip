using BuildingBlocks.Application.Messaging;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AddSozlesmeKalemi
{
    public record AddSozlesmeKalemiCommand : ICommand<Guid>
    {
        /// <summary>Route'tan doldurulur.</summary>
        public Guid SozlesmeId { get; init; }
        public string PozNo { get; init; } = string.Empty;
        public string Tanim { get; init; } = string.Empty;
        /// <summary>m³, m², ton, adet, mt ...</summary>
        public string Birim { get; init; } = string.Empty;
        public decimal Miktar { get; init; }
        public decimal BirimFiyat { get; init; }
    }
}
