using Application.Exceptions;
using Domain.Entities.Sozlesmeler;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme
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
