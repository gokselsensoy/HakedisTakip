using Application.Abstractions.QueryRepositories;
using Application.Features.Hakedisler.DTOs;
using Application.Features.Hakedisler.Mappings;
using Application.Features.Hakedisler.Queries.GetHakedisler;
using Application.Shared.Pagination;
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
