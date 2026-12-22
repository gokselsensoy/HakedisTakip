using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using Modules.ProgressPayment.Application.Features.Taseronlar.Mappings;
using Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronlar;
using BuildingBlocks.Application.Pagination;
using Modules.ProgressPayment.Infrastructure.Persistence;
using BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Modules.ProgressPayment.Infrastructure.Persistence.QueryRepositories
{
    public class TaseronQueryRepository : ITaseronQueryRepository
    {
        private readonly ProgressPaymentDbContext _context;

        public TaseronQueryRepository(ProgressPaymentDbContext context) => _context = context;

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
