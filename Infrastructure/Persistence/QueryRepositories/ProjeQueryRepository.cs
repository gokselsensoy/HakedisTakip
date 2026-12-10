using Application.Abstractions.QueryRepositories;
using Application.Features.Projeler.DTOs;
using Application.Features.Projeler.Mappings;
using Application.Features.Projeler.Queries.GetProjeler;
using Application.Shared.Pagination;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class ProjeQueryRepository : IProjeQueryRepository
    {
        private readonly ApplicationDbContext _context;

        public ProjeQueryRepository(ApplicationDbContext context) => _context = context;

        public Task<ProjeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Projeler.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(ProjeMappings.Projeksiyon)
                .FirstOrDefaultAsync(cancellationToken);

        public Task<PaginatedResponse<ProjeDto>> GetListAsync(GetProjelerQuery request, CancellationToken cancellationToken = default)
        {
            var query = _context.Projeler.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Arama))
            {
                var arama = $"%{request.Arama.Trim()}%";
                query = query.Where(p => EF.Functions.ILike(p.Kod, arama) || EF.Functions.ILike(p.Ad, arama));
            }

            return query
                .OrderBy(p => p.Kod)
                .Select(ProjeMappings.Projeksiyon)
                .ToPaginatedAsync(request, cancellationToken);
        }
    }
}
