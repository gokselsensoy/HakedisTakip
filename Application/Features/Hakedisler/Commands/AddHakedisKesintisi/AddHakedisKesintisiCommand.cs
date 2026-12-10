using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Hakedisler.Commands.AddHakedisKesintisi
{
    public record AddHakedisKesintisiCommand : ICommand<Guid>
    {
        /// <summary>Route'tan doldurulur.</summary>
        public Guid HakedisId { get; init; }
        public HakedisKesintiTuru Tur { get; init; }
        public string Aciklama { get; init; } = string.Empty;
        public decimal Tutar { get; init; }
    }
}
