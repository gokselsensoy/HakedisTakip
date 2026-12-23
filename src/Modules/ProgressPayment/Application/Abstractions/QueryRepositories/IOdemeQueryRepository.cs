using Modules.ProgressPayment.Application.Features.Odemeler;

namespace Modules.ProgressPayment.Application.Abstractions.QueryRepositories
{
    public interface IOdemeQueryRepository
    {
        /// <summary>Firmanın bütün onaylı hakedişlerinin ödeme ve teminat durumu.</summary>
        Task<OdemeRaporuDto> GetRaporAsync(DateOnly bugun, CancellationToken cancellationToken = default);
    }
}
