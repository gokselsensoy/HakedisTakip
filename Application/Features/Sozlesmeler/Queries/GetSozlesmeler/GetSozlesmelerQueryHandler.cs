using Application.Abstractions.QueryRepositories;
using Application.Features.Sozlesmeler.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Sozlesmeler.Queries.GetSozlesmeler
{
    public class GetSozlesmelerQueryHandler : IRequestHandler<GetSozlesmelerQuery, PaginatedResponse<SozlesmeListeDto>>
    {
        private readonly ISozlesmeQueryRepository _queryRepository;

        public GetSozlesmelerQueryHandler(ISozlesmeQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<SozlesmeListeDto>> Handle(GetSozlesmelerQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
