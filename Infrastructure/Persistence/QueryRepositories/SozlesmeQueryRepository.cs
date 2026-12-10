using Application.Abstractions.QueryRepositories;
using Application.Features.Sozlesmeler.DTOs;
using Application.Features.Sozlesmeler.Mappings;
using Application.Features.Sozlesmeler.Queries.GetSozlesmeler;
using Application.Shared.Pagination;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class SozlesmeQueryRepository : ISozlesmeQueryRepository
    {
        private readonly ApplicationDbContext _context;

        public SozlesmeQueryRepository(ApplicationDbContext context) => _context = context;

        public async Task<SozlesmeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var sonuc = await (
                from s in _context.Sozlesmeler.AsNoTracking().Include(s => s.Kalemler)
                join t in _context.Taseronlar.IgnoreQueryFilters() on s.TaseronId equals t.Id
                where s.Id == id
                select new { Sozlesme = s, t.Unvan })
                .FirstOrDefaultAsync(cancellationToken);

            return sonuc?.Sozlesme.ToDto(sonuc.Unvan);
        }

        public Task<PaginatedResponse<SozlesmeListeDto>> GetListAsync(GetSozlesmelerQuery request, CancellationToken cancellationToken = default)
        {
            var query = _context.Sozlesmeler.AsNoTracking();

            if (request.ProjeId.HasValue)
                query = query.Where(s => s.ProjeId == request.ProjeId);
            if (request.TaseronId.HasValue)
                query = query.Where(s => s.TaseronId == request.TaseronId);

            return (
                from s in query
                join t in _context.Taseronlar.IgnoreQueryFilters() on s.TaseronId equals t.Id
                orderby s.SozlesmeTarihi descending, s.SozlesmeNo
                select new SozlesmeListeDto(
                    s.Id,
                    s.ProjeId,
                    s.SozlesmeNo,
                    s.Konu,
                    t.Unvan,
                    s.SozlesmeTarihi,
                    s.Durum,
                    // SQL tarafında hesaplanır: Math.Round(x, 2) -> PostgreSQL round(numeric, 2). PostgreSQL numeric
                    // tipinde yarımları sıfırdan uzağa yuvarlar, yani domain'deki ParaHesabi.Yuvarla ile aynı sonucu verir.
                    // (MidpointRounding parametreli overload Npgsql tarafından SQL'e çevrilemez.)
                    s.Kalemler.Sum(k => Math.Round(k.Miktar * k.BirimFiyat, 2))))
                .ToPaginatedAsync(request, cancellationToken);
        }
    }
}
