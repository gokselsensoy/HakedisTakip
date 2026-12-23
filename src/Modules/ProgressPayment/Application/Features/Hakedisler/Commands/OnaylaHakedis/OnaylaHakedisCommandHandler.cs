using BuildingBlocks.Application.Services;
using Modules.ProgressPayment.Application.Services;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnaylaHakedis
{
    public class OnaylaHakedisCommandHandler : IRequestHandler<OnaylaHakedisCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _kullanici;

        public OnaylaHakedisCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork, ICurrentUserService kullanici)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
            _kullanici = kullanici;
        }

        public async Task<Unit> Handle(OnaylaHakedisCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            hakedis.Onayla(_kullanici.Onaylayan());

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
