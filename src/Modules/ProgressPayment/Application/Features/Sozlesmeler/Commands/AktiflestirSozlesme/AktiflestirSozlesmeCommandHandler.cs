using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme
{
    public class AktiflestirSozlesmeCommandHandler : IRequestHandler<AktiflestirSozlesmeCommand, Unit>
    {
        private readonly ISozlesmeRepository _sozlesmeRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AktiflestirSozlesmeCommandHandler(ISozlesmeRepository sozlesmeRepository, IUnitOfWork unitOfWork)
        {
            _sozlesmeRepository = sozlesmeRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(AktiflestirSozlesmeCommand request, CancellationToken cancellationToken)
        {
            var sozlesme = await _sozlesmeRepository.GetWithKalemlerAsync(request.SozlesmeId, cancellationToken)
                ?? throw new NotFoundException(nameof(Sozlesme), request.SozlesmeId);

            sozlesme.Aktiflestir();

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
