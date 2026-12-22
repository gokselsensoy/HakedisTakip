using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.ReddetHakedis
{
    public class ReddetHakedisCommandHandler : IRequestHandler<ReddetHakedisCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;

        public ReddetHakedisCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(ReddetHakedisCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            hakedis.Reddet(request.RedNotu);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
