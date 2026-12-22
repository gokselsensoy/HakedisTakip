using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using BuildingBlocks.Application.Pagination;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronlar
{
    public class GetTaseronlarQueryHandler : IRequestHandler<GetTaseronlarQuery, PaginatedResponse<TaseronDto>>
    {
        private readonly ITaseronQueryRepository _queryRepository;

        public GetTaseronlarQueryHandler(ITaseronQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<TaseronDto>> Handle(GetTaseronlarQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
