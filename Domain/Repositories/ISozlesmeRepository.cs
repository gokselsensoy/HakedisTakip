using Domain.Entities.Sozlesmeler;
using Domain.SeedWork;

namespace Domain.Repositories
{
    public interface ISozlesmeRepository : IRepository<Sozlesme>
    {
        Task<Sozlesme?> GetWithKalemlerAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> SozlesmeNoVarMiAsync(Guid projeId, string sozlesmeNo, CancellationToken cancellationToken = default);
    }
}
