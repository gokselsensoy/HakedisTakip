using Application.Abstractions.QueryRepositories;
using Application.Exceptions;
using Application.Features.Taseronlar.DTOs;
using Domain.Entities.Taseronlar;
using MediatR;

namespace Application.Features.Taseronlar.Queries.GetTaseronById
{
    public class GetTaseronByIdQueryHandler : IRequestHandler<GetTaseronByIdQuery, TaseronDto>
    {
        private readonly ITaseronQueryRepository _queryRepository;

        public GetTaseronByIdQueryHandler(ITaseronQueryRepository queryRepository) => _queryRepository = queryRepository;

        public async Task<TaseronDto> Handle(GetTaseronByIdQuery request, CancellationToken cancellationToken) =>
            await _queryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Taseron), request.Id);
    }
}
