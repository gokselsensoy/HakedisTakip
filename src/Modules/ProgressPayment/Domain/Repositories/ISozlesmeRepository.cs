using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Repositories
{
    public interface ISozlesmeRepository : IRepository<Sozlesme>
    {
        Task<Sozlesme?> GetWithKalemlerAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> SozlesmeNoVarMiAsync(Guid projeId, string sozlesmeNo, CancellationToken cancellationToken = default);
    }
}
