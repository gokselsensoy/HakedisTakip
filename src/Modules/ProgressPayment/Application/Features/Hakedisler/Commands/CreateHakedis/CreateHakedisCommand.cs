using BuildingBlocks.Application.Messaging;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis
{
    /// <summary>Sözleşmenin bir sonraki dönem hakedişini oluşturur (dönem no otomatik verilir).</summary>
    /// <param name="Kesin">Sözleşmenin son hakedişi; kapanış adımları tamamlanmış olmalıdır.</param>
    public record CreateHakedisCommand(Guid SozlesmeId, DateOnly DonemBaslangic, DateOnly DonemBitis, bool Kesin = false) : ICommand<Guid>;
}
