using Application.Exceptions;
using Domain.Entities.Hakedisler;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Hakedisler.Commands.OnaylaHakedis
{
    public class OnaylaHakedisCommandHandler : IRequestHandler<OnaylaHakedisCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;

        public OnaylaHakedisCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(OnaylaHakedisCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            hakedis.Onayla();

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
