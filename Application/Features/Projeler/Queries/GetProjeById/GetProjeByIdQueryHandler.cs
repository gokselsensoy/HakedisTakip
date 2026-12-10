using Application.Abstractions.QueryRepositories;
using Application.Exceptions;
using Application.Features.Projeler.DTOs;
using Domain.Entities.Projeler;
using MediatR;

namespace Application.Features.Projeler.Queries.GetProjeById
{
    public class GetProjeByIdQueryHandler : IRequestHandler<GetProjeByIdQuery, ProjeDto>
    {
        private readonly IProjeQueryRepository _queryRepository;

        public GetProjeByIdQueryHandler(IProjeQueryRepository queryRepository) => _queryRepository = queryRepository;

        public async Task<ProjeDto> Handle(GetProjeByIdQuery request, CancellationToken cancellationToken) =>
            await _queryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Proje), request.Id);
    }
}
