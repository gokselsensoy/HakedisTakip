using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeler;
using BuildingBlocks.Application.Pagination;

namespace Modules.ProgressPayment.Application.Abstractions.QueryRepositories
{
    public interface ISozlesmeQueryRepository
    {
        Task<SozlesmeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<SozlesmeListeDto>> GetListAsync(GetSozlesmelerQuery query, CancellationToken cancellationToken = default);
    }
}
