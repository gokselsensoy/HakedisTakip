using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Repositories
{
    public interface IHakedisRepository : IRepository<Hakedis>
    {
        /// <summary>Hakedişi kalemleri ve kesintileriyle birlikte getirir.</summary>
        Task<Hakedis?> GetWithDetaylarAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>Sözleşmenin bütün hakedişleri, dönem sırasıyla (fiyat farkının geriye dönük hesabı için).</summary>
        Task<List<Hakedis>> GetSozlesmeHakedisleriAsync(Guid sozlesmeId, CancellationToken cancellationToken = default);

        /// <summary>Sözleşmenin en son (en büyük dönem no'lu) hakedişini kalemleriyle getirir.</summary>
        Task<Hakedis?> GetSonHakedisAsync(Guid sozlesmeId, CancellationToken cancellationToken = default);
    }
}
