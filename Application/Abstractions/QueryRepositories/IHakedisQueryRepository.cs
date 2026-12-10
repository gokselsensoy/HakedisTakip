using Application.Features.Hakedisler.DTOs;
using Application.Features.Hakedisler.Queries.GetHakedisler;
using Application.Shared.Pagination;

namespace Application.Abstractions.QueryRepositories
{
    public interface IHakedisQueryRepository
    {
        Task<HakedisDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<HakedisListeDto>> GetListAsync(GetHakedislerQuery query, CancellationToken cancellationToken = default);

        /// <summary>Rapor (Excel/PDF) için hakediş + proje, taşeron ve sözleşme başlık bilgileri.</summary>
        Task<HakedisRaporVerisiDto?> GetRaporVerisiAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
