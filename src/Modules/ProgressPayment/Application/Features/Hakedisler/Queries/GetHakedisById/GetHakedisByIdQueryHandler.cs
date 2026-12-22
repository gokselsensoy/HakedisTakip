using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisById
{
    public class GetHakedisByIdQueryHandler : IRequestHandler<GetHakedisByIdQuery, HakedisDto>
    {
        private readonly IHakedisQueryRepository _queryRepository;

        public GetHakedisByIdQueryHandler(IHakedisQueryRepository queryRepository) => _queryRepository = queryRepository;

        public async Task<HakedisDto> Handle(GetHakedisByIdQuery request, CancellationToken cancellationToken) =>
            await _queryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Hakedis), request.Id);
    }
}
