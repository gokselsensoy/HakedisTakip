using Domain.Entities.Hakedisler;
using Domain.SeedWork;

namespace Domain.Repositories
{
    public interface IHakedisRepository : IRepository<Hakedis>
    {
        /// <summary>Hakedişi kalemleri ve kesintileriyle birlikte getirir.</summary>
        Task<Hakedis?> GetWithDetaylarAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>Sözleşmenin en son (en büyük dönem no'lu) hakedişini kalemleriyle getirir.</summary>
        Task<Hakedis?> GetSonHakedisAsync(Guid sozlesmeId, CancellationToken cancellationToken = default);
    }
}
