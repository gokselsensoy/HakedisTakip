using Application.Features.Projeler.DTOs;
using Application.Features.Projeler.Queries.GetProjeler;
using Application.Shared.Pagination;

namespace Application.Abstractions.QueryRepositories
{
    public interface IProjeQueryRepository
    {
        Task<ProjeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<ProjeDto>> GetListAsync(GetProjelerQuery query, CancellationToken cancellationToken = default);
    }
}
