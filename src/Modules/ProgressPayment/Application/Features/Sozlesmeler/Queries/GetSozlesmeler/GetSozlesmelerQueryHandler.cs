using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using BuildingBlocks.Application.Pagination;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeler
{
    public class GetSozlesmelerQueryHandler : IRequestHandler<GetSozlesmelerQuery, PaginatedResponse<SozlesmeListeDto>>
    {
        private readonly ISozlesmeQueryRepository _queryRepository;

        public GetSozlesmelerQueryHandler(ISozlesmeQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<SozlesmeListeDto>> Handle(GetSozlesmelerQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
