using Application.Exceptions;
using Domain.Entities.Sozlesmeler;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Sozlesmeler.Commands.RemoveSozlesmeKalemi
{
    public class RemoveSozlesmeKalemiCommandHandler : IRequestHandler<RemoveSozlesmeKalemiCommand, Unit>
    {
        private readonly ISozlesmeRepository _sozlesmeRepository;
        private readonly IUnitOfWork _unitOfWork;

        public RemoveSozlesmeKalemiCommandHandler(ISozlesmeRepository sozlesmeRepository, IUnitOfWork unitOfWork)
        {
            _sozlesmeRepository = sozlesmeRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(RemoveSozlesmeKalemiCommand request, CancellationToken cancellationToken)
        {
            var sozlesme = await _sozlesmeRepository.GetWithKalemlerAsync(request.SozlesmeId, cancellationToken)
                ?? throw new NotFoundException(nameof(Sozlesme), request.SozlesmeId);

            sozlesme.KalemSil(request.KalemId);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
