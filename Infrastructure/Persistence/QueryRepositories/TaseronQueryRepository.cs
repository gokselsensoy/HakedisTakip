using Application.Abstractions.QueryRepositories;
using Application.Features.Taseronlar.DTOs;
using Application.Features.Taseronlar.Mappings;
using Application.Features.Taseronlar.Queries.GetTaseronlar;
using Application.Shared.Pagination;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class TaseronQueryRepository : ITaseronQueryRepository
    {
        private readonly ApplicationDbContext _context;

        public TaseronQueryRepository(ApplicationDbContext context) => _context = context;

        public Task<TaseronDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Taseronlar.AsNoTracking()
                .Where(t => t.Id == id)
                .Select(TaseronMappings.Projeksiyon)
                .FirstOrDefaultAsync(cancellationToken);

        public Task<PaginatedResponse<TaseronDto>> GetListAsync(GetTaseronlarQuery request, CancellationToken cancellationToken = default)
        {
            var query = _context.Taseronlar.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Arama))
            {
                var arama = $"%{request.Arama.Trim()}%";
                query = query.Where(t => EF.Functions.ILike(t.Unvan, arama) || EF.Functions.ILike(t.VergiNo, arama));
            }

            return query
                .OrderBy(t => t.Unvan)
                .Select(TaseronMappings.Projeksiyon)
                .ToPaginatedAsync(request, cancellationToken);
        }
    }
}
