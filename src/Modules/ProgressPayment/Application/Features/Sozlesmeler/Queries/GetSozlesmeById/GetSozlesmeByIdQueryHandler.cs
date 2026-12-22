using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeById
{
    public class GetSozlesmeByIdQueryHandler : IRequestHandler<GetSozlesmeByIdQuery, SozlesmeDto>
    {
        private readonly ISozlesmeQueryRepository _queryRepository;

        public GetSozlesmeByIdQueryHandler(ISozlesmeQueryRepository queryRepository) => _queryRepository = queryRepository;

        public async Task<SozlesmeDto> Handle(GetSozlesmeByIdQuery request, CancellationToken cancellationToken) =>
            await _queryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Sozlesme), request.Id);
    }
}
