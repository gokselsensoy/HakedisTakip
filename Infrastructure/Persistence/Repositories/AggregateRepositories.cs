using Domain.Entities.Hakedisler;
using Domain.Entities.Projeler;
using Domain.Entities.Sozlesmeler;
using Domain.Entities.Taseronlar;
using Domain.Repositories;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class ProjeRepository : BaseRepository<Proje>, IProjeRepository
    {
        public ProjeRepository(ApplicationDbContext context) : base(context) { }

        public Task<bool> KodVarMiAsync(string kod, CancellationToken cancellationToken = default) =>
            _context.Projeler.AnyAsync(p => p.Kod == kod, cancellationToken);
    }

    public class TaseronRepository : BaseRepository<Taseron>, ITaseronRepository
    {
        public TaseronRepository(ApplicationDbContext context) : base(context) { }

        public Task<bool> VergiNoVarMiAsync(string vergiNo, CancellationToken cancellationToken = default) =>
            _context.Taseronlar.AnyAsync(t => t.VergiNo == vergiNo, cancellationToken);
    }

    public class SozlesmeRepository : BaseRepository<Sozlesme>, ISozlesmeRepository
    {
        public SozlesmeRepository(ApplicationDbContext context) : base(context) { }

        public Task<Sozlesme?> GetWithKalemlerAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Sozlesmeler
                .Include(s => s.Kalemler)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        public Task<bool> SozlesmeNoVarMiAsync(Guid projeId, string sozlesmeNo, CancellationToken cancellationToken = default) =>
            _context.Sozlesmeler.AnyAsync(s => s.ProjeId == projeId && s.SozlesmeNo == sozlesmeNo, cancellationToken);
    }

    public class HakedisRepository : BaseRepository<Hakedis>, IHakedisRepository
    {
        public HakedisRepository(ApplicationDbContext context) : base(context) { }

        public Task<Hakedis?> GetWithDetaylarAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Hakedisler
                .Include(h => h.Kalemler)
                .Include(h => h.Kesintiler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        public Task<Hakedis?> GetSonHakedisAsync(Guid sozlesmeId, CancellationToken cancellationToken = default) =>
            _context.Hakedisler
                .Include(h => h.Kalemler)
                .Where(h => h.SozlesmeId == sozlesmeId)
                .OrderByDescending(h => h.DonemNo)
                .FirstOrDefaultAsync(cancellationToken);
    }
}
