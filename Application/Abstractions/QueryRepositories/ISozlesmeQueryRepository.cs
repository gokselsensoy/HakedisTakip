using Application.Features.Sozlesmeler.DTOs;
using Application.Features.Sozlesmeler.Queries.GetSozlesmeler;
using Application.Shared.Pagination;

namespace Application.Abstractions.QueryRepositories
{
    public interface ISozlesmeQueryRepository
    {
        Task<SozlesmeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<SozlesmeListeDto>> GetListAsync(GetSozlesmelerQuery query, CancellationToken cancellationToken = default);
    }
}
