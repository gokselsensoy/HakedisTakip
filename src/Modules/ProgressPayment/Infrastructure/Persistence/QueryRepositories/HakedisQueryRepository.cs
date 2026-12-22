using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Application.Features.Hakedisler.Mappings;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisler;
using BuildingBlocks.Application.Pagination;
using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Modules.Projects.Contracts;

namespace Modules.ProgressPayment.Infrastructure.Persistence.QueryRepositories
{
    /// <summary>
    /// Hakediş tutarları domain'de hesaplandığı için sorgular aggregate'i (AsNoTracking) yükleyip
    /// bellekte DTO'ya çevirir. Bir sözleşmenin hakediş sayısı onlarla sınırlı olduğundan maliyet düşüktür.
    /// </summary>
    public class HakedisQueryRepository : IHakedisQueryRepository
    {
        private readonly ProgressPaymentDbContext _context;
        private readonly IProjectDirectory _projeler;

        public HakedisQueryRepository(ProgressPaymentDbContext context, IProjectDirectory projeler)
        {
            _context = context;
            _projeler = projeler;
        }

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

            // Başlık bilgileri sözleşme + taşeron bu modülden, proje Projects modülünden.
            var baslik = await (
                    from s in _context.Sozlesmeler.AsNoTracking()
                    join t in _context.Taseronlar.AsNoTracking() on s.TaseronId equals t.Id
                    where s.Id == hakedis.SozlesmeId
                    select new { s.ProjeId, t.Unvan, t.VergiNo, s.SozlesmeNo, s.Konu, s.SozlesmeTarihi })
                .FirstOrDefaultAsync(cancellationToken);

            if (baslik is null || await _projeler.FindAsync(baslik.ProjeId, cancellationToken) is not { } proje)
                return null;

            // Sözleşme bedeli, hakedişe kopyalanmış (snapshot) kalem miktar ve fiyatlarından hesaplanır;
            // böylece rapordaki bedel, hakedişin dayandığı sözleşme haliyle tutarlı olur.
            var sozlesmeBedeli = hakedis.Kalemler.Sum(k => ParaHesabi.Yuvarla(k.SozlesmeMiktari * k.BirimFiyat));

            return new HakedisRaporVerisiDto(
                hakedis,
                proje.Code,
                proje.Name,
                proje.Location,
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
