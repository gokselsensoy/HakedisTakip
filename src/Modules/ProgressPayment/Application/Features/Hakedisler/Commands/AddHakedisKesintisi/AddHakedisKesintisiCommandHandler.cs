using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.AddHakedisKesintisi
{
    public class AddHakedisKesintisiCommandHandler : IRequestHandler<AddHakedisKesintisiCommand, Guid>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AddHakedisKesintisiCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(AddHakedisKesintisiCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            var kesinti = hakedis.KesintiEkle(request.Tur, request.Aciklama, request.Tutar);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return kesinti.Id;
        }
    }
}
