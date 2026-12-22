using BuildingBlocks.Application.Messaging;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis
{
    /// <summary>Sözleşmenin bir sonraki dönem hakedişini oluşturur (dönem no otomatik verilir).</summary>
    public record CreateHakedisCommand(Guid SozlesmeId, DateOnly DonemBaslangic, DateOnly DonemBitis) : ICommand<Guid>;
}
