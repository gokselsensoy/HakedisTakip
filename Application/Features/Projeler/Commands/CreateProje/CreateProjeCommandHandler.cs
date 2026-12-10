using Application.Common;
using Domain.Entities.Projeler;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Projeler.Commands.CreateProje
{
    public class CreateProjeCommandHandler : IRequestHandler<CreateProjeCommand, Guid>
    {
        private readonly IProjeRepository _projeRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateProjeCommandHandler(IProjeRepository projeRepository, IUnitOfWork unitOfWork)
        {
            _projeRepository = projeRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateProjeCommand request, CancellationToken cancellationToken)
        {
            var proje = Proje.Olustur(request.Kod, request.Ad, request.Konum, request.BaslangicTarihi);

            if (await _projeRepository.KodVarMiAsync(proje.Kod, cancellationToken))
                throw new DomainException($"'{proje.Kod}' kodlu proje zaten var.", ApplicationErrorCodes.KayitZatenVar);

            _projeRepository.Add(proje);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return proje.Id;
        }
    }
}
