using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Repositories
{
    public class OdemeTakibiRepository(ProgressPaymentDbContext context) : BaseRepository<OdemeTakibi>(context), IOdemeTakibiRepository
    {
        public Task<OdemeTakibi?> GetByHakedisAsync(Guid hakedisId, CancellationToken cancellationToken = default) =>
            _context.OdemeTakipleri.Include(t => t.Odemeler).FirstOrDefaultAsync(t => t.HakedisId == hakedisId, cancellationToken);
    }

    public class TeminatIadesiRepository(ProgressPaymentDbContext context) : BaseRepository<TeminatIadesi>(context), ITeminatIadesiRepository
    {
        public Task<List<TeminatIadesi>> GetSozlesmeIadeleriAsync(Guid sozlesmeId, CancellationToken cancellationToken = default) =>
            _context.TeminatIadeleri.Where(i => i.SozlesmeId == sozlesmeId).ToListAsync(cancellationToken);
    }
}
