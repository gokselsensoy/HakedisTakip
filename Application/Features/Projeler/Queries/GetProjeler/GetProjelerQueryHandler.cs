using Application.Abstractions.QueryRepositories;
using Application.Features.Projeler.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Projeler.Queries.GetProjeler
{
    public class GetProjelerQueryHandler : IRequestHandler<GetProjelerQuery, PaginatedResponse<ProjeDto>>
    {
        private readonly IProjeQueryRepository _queryRepository;

        public GetProjelerQueryHandler(IProjeQueryRepository queryRepository) => _queryRepository = queryRepository;

        public Task<PaginatedResponse<ProjeDto>> Handle(GetProjelerQuery request, CancellationToken cancellationToken) =>
            _queryRepository.GetListAsync(request, cancellationToken);
    }
}
