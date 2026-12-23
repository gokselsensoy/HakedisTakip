using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Domain.Entities.Odemeler;

namespace Modules.ProgressPayment.Domain.Repositories
{
    public interface IOdemeTakibiRepository : IRepository<OdemeTakibi>
    {
        Task<OdemeTakibi?> GetByHakedisAsync(Guid hakedisId, CancellationToken cancellationToken = default);
    }

    public interface ITeminatIadesiRepository : IRepository<TeminatIadesi>
    {
        Task<List<TeminatIadesi>> GetSozlesmeIadeleriAsync(Guid sozlesmeId, CancellationToken cancellationToken = default);
    }
}
