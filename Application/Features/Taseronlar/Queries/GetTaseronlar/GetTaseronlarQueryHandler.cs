using Application.Abstractions.QueryRepositories;
using Application.Features.Taseronlar.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Taseronlar.Queries.GetTaseronlar
{
    public class GetTaseronlarQueryHandler : IRequestHandler<GetTaseronlarQuery, PaginatedResponse<TaseronDto>>
    {
        private readonly ITaseronQueryRepository _queryRepository;

        public GetTaseronlarQueryHandler(ITaseronQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<TaseronDto>> Handle(GetTaseronlarQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
