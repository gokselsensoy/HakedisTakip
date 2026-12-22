using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronById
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
