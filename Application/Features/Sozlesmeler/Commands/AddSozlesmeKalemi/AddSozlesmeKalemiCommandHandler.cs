using Application.Exceptions;
using Domain.Entities.Sozlesmeler;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Sozlesmeler.Commands.AddSozlesmeKalemi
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
