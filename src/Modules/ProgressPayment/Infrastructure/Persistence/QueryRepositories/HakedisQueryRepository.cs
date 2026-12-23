using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Application.Features.Hakedisler.Mappings;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisler;
using BuildingBlocks.Application.Pagination;
using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Enums;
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
                .Include(h => h.OnayKayitlari)
                .Include(h => h.FiyatFarklari)
                .Include(h => h.MetrajSatirlari)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
            if (hakedis is null)
                return null;
            var dosyalar = await _context.EkDosyalar.AsNoTracking()
                .Where(d => d.HakedisId == id).OrderBy(d => d.CreatedAt).ToListAsync(cancellationToken);

            var onceki = await (
                    from h in _context.Hakedisler.AsNoTracking()
                    where h.SozlesmeId == hakedis.SozlesmeId && h.DonemNo < hakedis.DonemNo
                    from m in h.MetrajSatirlari
                    where m.Kaynak == MetrajKaynagi.Ifc && m.KaynakRef != null
                    from k in h.Kalemler
                    where k.Id == m.HakedisKalemiId
                    select new { k.PozNo, Satir = m })
                .ToListAsync(cancellationToken);

            return hakedis.ToDto() with
            {
                EkDosyalar = dosyalar.Select(d => d.ToDto()).ToList(),
                OncekiModelMetraji = onceki.GroupBy(o => (o.PozNo, o.Satir.KaynakRef))
                    .Select(g => new OncekiModelMetrajiDto(g.Key.PozNo, g.Key.KaynakRef!, g.Sum(o => o.Satir.Miktar))).ToList()
            };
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
                .Include(h => h.FiyatFarklari)
                .AsSplitQuery()
                .ToListAsync(cancellationToken);

            return new PaginatedResponse<HakedisListeDto>(
                hakedisler.Select(h => h.ToListeDto()).ToList(), count, request.PageNumber, request.PageSize);
        }
    }
}
