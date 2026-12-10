using Application.Abstractions.QueryRepositories;
using Application.Features.Hakedisler.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Hakedisler.Queries.GetHakedisler
{
    public class GetHakedislerQueryHandler : IRequestHandler<GetHakedislerQuery, PaginatedResponse<HakedisListeDto>>
    {
        private readonly IHakedisQueryRepository _queryRepository;

        public GetHakedislerQueryHandler(IHakedisQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<HakedisListeDto>> Handle(GetHakedislerQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
