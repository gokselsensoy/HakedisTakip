using Application.Abstractions.QueryRepositories;
using Application.Features.Hakedisler.DTOs;
using Application.Features.Hakedisler.Mappings;
using Application.Features.Hakedisler.Queries.GetHakedisler;
using Application.Shared.Pagination;
using Domain.Common;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.QueryRepositories
{
    /// <summary>
    /// Hakediş tutarları domain'de hesaplandığı için sorgular aggregate'i (AsNoTracking) yükleyip
    /// bellekte DTO'ya çevirir. Bir sözleşmenin hakediş sayısı onlarla sınırlı olduğundan maliyet düşüktür.
    /// </summary>
    public class HakedisQueryRepository : IHakedisQueryRepository
    {
        private readonly ApplicationDbContext _context;

        public HakedisQueryRepository(ApplicationDbContext context) => _context = context;

        public async Task<HakedisDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var hakedis = await _context.Hakedisler.AsNoTracking()
                .Include(h => h.Kalemler)
                .Include(h => h.Kesintiler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            return hakedis?.ToDto();
        }

        public async Task<HakedisRaporVerisiDto?> GetRaporVerisiAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var hakedis = await GetByIdAsync(id, cancellationToken);
            if (hakedis is null)
                return null;

            // Başlık bilgileri tek sorguda: sözleşme + proje + taşeron.
            var baslik = await (
                    from s in _context.Sozlesmeler.AsNoTracking()
                    join p in _context.Projeler.AsNoTracking() on s.ProjeId equals p.Id
                    join t in _context.Taseronlar.AsNoTracking() on s.TaseronId equals t.Id
                    where s.Id == hakedis.SozlesmeId
                    select new { p.Kod, p.Ad, p.Konum, t.Unvan, t.VergiNo, s.SozlesmeNo, s.Konu, s.SozlesmeTarihi })
                .FirstOrDefaultAsync(cancellationToken);

            if (baslik is null)
                return null;

            // Sözleşme bedeli, hakedişe kopyalanmış (snapshot) kalem miktar ve fiyatlarından hesaplanır;
            // böylece rapordaki bedel, hakedişin dayandığı sözleşme haliyle tutarlı olur.
            var sozlesmeBedeli = hakedis.Kalemler.Sum(k => ParaHesabi.Yuvarla(k.SozlesmeMiktari * k.BirimFiyat));

            return new HakedisRaporVerisiDto(
                hakedis,
                baslik.Kod,
                baslik.Ad,
                baslik.Konum,
                baslik.Unvan,
                baslik.VergiNo,
                baslik.SozlesmeNo,
                baslik.Konu,
                baslik.SozlesmeTarihi,
                sozlesmeBedeli);
        }

        public async Task<PaginatedResponse<HakedisListeDto>> GetListAsync(GetHakedislerQuery request, CancellationToken cancellationToken = default)
        {
            var query = _context.Hakedisler.AsNoTracking().Where(h => h.SozlesmeId == request.SozlesmeId);

            var count = await query.CountAsync(cancellationToken);
            var hakedisler = await query
                .OrderByDescending(h => h.DonemNo)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Include(h => h.Kalemler)
                .Include(h => h.Kesintiler)
                .AsSplitQuery()
                .ToListAsync(cancellationToken);

            return new PaginatedResponse<HakedisListeDto>(
                hakedisler.Select(h => h.ToListeDto()).ToList(), count, request.PageNumber, request.PageSize);
        }
    }
}
