using BuildingBlocks.Application.Pagination;
using Modules.ProgressPayment.Application.Features.Denetim;
using Modules.ProgressPayment.Application.Features.Endeksler;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;

namespace Modules.ProgressPayment.Application.Abstractions.QueryRepositories
{
    public interface IYardimciQueryRepository
    {
        Task<List<EndeksDto>> GetEndekslerAsync(int? yil, CancellationToken cancellationToken = default);
        Task<List<IsDegisikligi>> GetIsDegisiklikleriAsync(Guid sozlesmeId, CancellationToken cancellationToken = default);
        Task<EkDosya?> GetEkDosyaAsync(Guid hakedisId, Guid ekDosyaId, CancellationToken cancellationToken = default);
        Task<PaginatedResponse<DenetimKaydiDto>> GetDenetimKayitlariAsync(GetDenetimKayitlariQuery query, CancellationToken cancellationToken = default);
        Task<DenetimDogrulamaDto> DogrulaDenetimAsync(CancellationToken cancellationToken = default);
    }
}
