using BuildingBlocks.Application.Common;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Commands.CreateTaseron
{
    public class CreateTaseronCommandHandler : IRequestHandler<CreateTaseronCommand, Guid>
    {
        private readonly ITaseronRepository _taseronRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateTaseronCommandHandler(ITaseronRepository taseronRepository, IUnitOfWork unitOfWork)
        {
            _taseronRepository = taseronRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateTaseronCommand request, CancellationToken cancellationToken)
        {
            var taseron = Taseron.Olustur(request.Unvan, request.VergiNo, request.YetkiliKisi, request.Telefon, request.Eposta);

            if (await _taseronRepository.VergiNoVarMiAsync(taseron.VergiNo, cancellationToken))
                throw new DomainException($"'{taseron.VergiNo}' vergi numaralı taşeron zaten kayıtlı.", ApplicationErrorCodes.KayitZatenVar);

            _taseronRepository.Add(taseron);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return taseron.Id;
        }
    }
}
