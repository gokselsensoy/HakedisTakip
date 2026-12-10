using Application.Features.Taseronlar.DTOs;
using Application.Features.Taseronlar.Queries.GetTaseronlar;
using Application.Shared.Pagination;

namespace Application.Abstractions.QueryRepositories
{
    public interface ITaseronQueryRepository
    {
        Task<TaseronDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<TaseronDto>> GetListAsync(GetTaseronlarQuery query, CancellationToken cancellationToken = default);
    }
}
