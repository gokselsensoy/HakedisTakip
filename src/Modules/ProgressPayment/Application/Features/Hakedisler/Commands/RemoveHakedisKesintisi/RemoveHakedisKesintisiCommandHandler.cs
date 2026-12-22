using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.RemoveHakedisKesintisi
{
    public class RemoveHakedisKesintisiCommandHandler : IRequestHandler<RemoveHakedisKesintisiCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;

        public RemoveHakedisKesintisiCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(RemoveHakedisKesintisiCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            hakedis.KesintiKaldir(request.KesintiId);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
