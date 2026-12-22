using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.RemoveSozlesmeKalemi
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
