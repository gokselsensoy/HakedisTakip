using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Mappings;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeler;
using BuildingBlocks.Application.Pagination;
using Modules.ProgressPayment.Infrastructure.Persistence;
using BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Modules.ProgressPayment.Infrastructure.Persistence.QueryRepositories
{
    public class SozlesmeQueryRepository : ISozlesmeQueryRepository
    {
        private readonly ProgressPaymentDbContext _context;

        public SozlesmeQueryRepository(ProgressPaymentDbContext context) => _context = context;

        public async Task<SozlesmeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            // Silinmiş taşeronun unvanı eski sözleşmede görünmeye devam eder. IgnoreQueryFilters sorgunun TAMAMINA
            // uygulandığı için yalnız SoftDelete kapatılır; firma filtresi her zaman açık kalır.
            var sonuc = await (
                from s in _context.Sozlesmeler.AsNoTracking().Include(s => s.Kalemler)
                join t in _context.Taseronlar on s.TaseronId equals t.Id
                where s.Id == id && !s.IsDeleted
                select new { Sozlesme = s, t.Unvan })
                .IgnoreQueryFilters([QueryFilters.SoftDelete])
                .FirstOrDefaultAsync(cancellationToken);

            return sonuc?.Sozlesme.ToDto(sonuc.Unvan);
        }

        public Task<PaginatedResponse<SozlesmeListeDto>> GetListAsync(GetSozlesmelerQuery request, CancellationToken cancellationToken = default)
        {
            var query = _context.Sozlesmeler.AsNoTracking().Where(s => !s.IsDeleted);

            if (request.ProjeId.HasValue)
                query = query.Where(s => s.ProjeId == request.ProjeId);
            if (request.TaseronId.HasValue)
                query = query.Where(s => s.TaseronId == request.TaseronId);

            return (
                from s in query
                join t in _context.Taseronlar on s.TaseronId equals t.Id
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
                .IgnoreQueryFilters([QueryFilters.SoftDelete])
                .ToPaginatedAsync(request, cancellationToken);
        }
    }
}
