using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using Modules.ProgressPayment.Domain.Repositories;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Repositories
{
    public class TaseronRepository : BaseRepository<Taseron>, ITaseronRepository
    {
        public TaseronRepository(ProgressPaymentDbContext context) : base(context) { }

        public Task<bool> VergiNoVarMiAsync(string vergiNo, CancellationToken cancellationToken = default) =>
            _context.Taseronlar.AnyAsync(t => t.VergiNo == vergiNo, cancellationToken);
    }

    public class SozlesmeRepository : BaseRepository<Sozlesme>, ISozlesmeRepository
    {
        public SozlesmeRepository(ProgressPaymentDbContext context) : base(context) { }

        public Task<Sozlesme?> GetWithKalemlerAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Sozlesmeler
                .Include(s => s.Kalemler)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        public Task<bool> SozlesmeNoVarMiAsync(Guid projeId, string sozlesmeNo, CancellationToken cancellationToken = default) =>
            _context.Sozlesmeler.AnyAsync(s => s.ProjeId == projeId && s.SozlesmeNo == sozlesmeNo, cancellationToken);
    }

    public class HakedisRepository : BaseRepository<Hakedis>, IHakedisRepository
    {
        public HakedisRepository(ProgressPaymentDbContext context) : base(context) { }

        public Task<Hakedis?> GetWithDetaylarAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Hakedisler
                .Include(h => h.Kalemler)
                .Include(h => h.Kesintiler)
                .Include(h => h.OnayKayitlari)
                .Include(h => h.FiyatFarklari)
                .Include(h => h.MetrajSatirlari)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        public Task<List<Hakedis>> GetSozlesmeHakedisleriAsync(Guid sozlesmeId, CancellationToken cancellationToken = default) =>
            _context.Hakedisler
                .Include(h => h.Kalemler)
                .Include(h => h.FiyatFarklari)
                .AsSplitQuery()
                .Where(h => h.SozlesmeId == sozlesmeId)
                .OrderBy(h => h.DonemNo)
                .ToListAsync(cancellationToken);

        public Task<Hakedis?> GetSonHakedisAsync(Guid sozlesmeId, CancellationToken cancellationToken = default) =>
            _context.Hakedisler
                .Include(h => h.Kalemler)
                .Include(h => h.FiyatFarklari)
                .AsSplitQuery()
                .Where(h => h.SozlesmeId == sozlesmeId)
                .OrderByDescending(h => h.DonemNo)
                .FirstOrDefaultAsync(cancellationToken);
    }
}
