using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using MediatR;
using Modules.Projects.Contracts;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.CreateSozlesme
{
    public class CreateSozlesmeCommandHandler : IRequestHandler<CreateSozlesmeCommand, Guid>
    {
        private readonly ISozlesmeRepository _sozlesmeRepository;
        private readonly IProjectDirectory _projeler;
        private readonly ITaseronRepository _taseronRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateSozlesmeCommandHandler(
            ISozlesmeRepository sozlesmeRepository,
            IProjectDirectory projeler,
            ITaseronRepository taseronRepository,
            IUnitOfWork unitOfWork)
        {
            _sozlesmeRepository = sozlesmeRepository;
            _projeler = projeler;
            _taseronRepository = taseronRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateSozlesmeCommand request, CancellationToken cancellationToken)
        {
            _ = await _projeler.FindAsync(request.ProjeId, cancellationToken)
                ?? throw new NotFoundException("Proje", request.ProjeId);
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
                request.Profil.ToDomain());

            _sozlesmeRepository.Add(sozlesme);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return sozlesme.Id;
        }
    }
}
