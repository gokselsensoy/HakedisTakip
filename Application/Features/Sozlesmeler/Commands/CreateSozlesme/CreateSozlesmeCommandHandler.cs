using Application.Common;
using Application.Exceptions;
using Domain.Entities.Projeler;
using Domain.Entities.Sozlesmeler;
using Domain.Entities.Taseronlar;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.Sozlesmeler.Commands.CreateSozlesme
{
    public class CreateSozlesmeCommandHandler : IRequestHandler<CreateSozlesmeCommand, Guid>
    {
        private readonly ISozlesmeRepository _sozlesmeRepository;
        private readonly IProjeRepository _projeRepository;
        private readonly ITaseronRepository _taseronRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateSozlesmeCommandHandler(
            ISozlesmeRepository sozlesmeRepository,
            IProjeRepository projeRepository,
            ITaseronRepository taseronRepository,
            IUnitOfWork unitOfWork)
        {
            _sozlesmeRepository = sozlesmeRepository;
            _projeRepository = projeRepository;
            _taseronRepository = taseronRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateSozlesmeCommand request, CancellationToken cancellationToken)
        {
            _ = await _projeRepository.GetByIdAsync(request.ProjeId, cancellationToken)
                ?? throw new NotFoundException(nameof(Proje), request.ProjeId);
            _ = await _taseronRepository.GetByIdAsync(request.TaseronId, cancellationToken)
                ?? throw new NotFoundException(nameof(Taseron), request.TaseronId);

            if (await _sozlesmeRepository.SozlesmeNoVarMiAsync(request.ProjeId, request.SozlesmeNo.Trim(), cancellationToken))
                throw new DomainException($"Bu projede '{request.SozlesmeNo}' numaralı sözleşme zaten var.", ApplicationErrorCodes.KayitZatenVar);

            var sozlesme = Sozlesme.Olustur(
                request.ProjeId,
                request.TaseronId,
                request.SozlesmeNo,
                request.Konu,
                request.SozlesmeTarihi,
                new KesintiOranlari(request.TeminatOrani, request.KdvOrani, request.KdvTevkifatOrani));

            _sozlesmeRepository.Add(sozlesme);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return sozlesme.Id;
        }
    }
}
