using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AddSozlesmeKalemi
{
    public class AddSozlesmeKalemiCommandHandler : IRequestHandler<AddSozlesmeKalemiCommand, Guid>
    {
        private readonly ISozlesmeRepository _sozlesmeRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AddSozlesmeKalemiCommandHandler(ISozlesmeRepository sozlesmeRepository, IUnitOfWork unitOfWork)
        {
            _sozlesmeRepository = sozlesmeRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(AddSozlesmeKalemiCommand request, CancellationToken cancellationToken)
        {
            var sozlesme = await _sozlesmeRepository.GetWithKalemlerAsync(request.SozlesmeId, cancellationToken)
                ?? throw new NotFoundException(nameof(Sozlesme), request.SozlesmeId);

            var kalem = sozlesme.KalemEkle(request.PozNo, request.Tanim, request.Birim, request.Miktar, request.BirimFiyat);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return kalem.Id;
        }
    }
}
