using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using BuildingBlocks.Application.Pagination;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisler
{
    public class GetHakedislerQueryHandler : IRequestHandler<GetHakedislerQuery, PaginatedResponse<HakedisListeDto>>
    {
        private readonly IHakedisQueryRepository _queryRepository;

        public GetHakedislerQueryHandler(IHakedisQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<HakedisListeDto>> Handle(GetHakedislerQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
