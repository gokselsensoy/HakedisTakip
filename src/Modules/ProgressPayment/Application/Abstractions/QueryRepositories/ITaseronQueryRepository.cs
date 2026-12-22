using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronlar;
using BuildingBlocks.Application.Pagination;

namespace Modules.ProgressPayment.Application.Abstractions.QueryRepositories
{
    public interface ITaseronQueryRepository
    {
        Task<TaseronDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<TaseronDto>> GetListAsync(GetTaseronlarQuery query, CancellationToken cancellationToken = default);
    }
}
