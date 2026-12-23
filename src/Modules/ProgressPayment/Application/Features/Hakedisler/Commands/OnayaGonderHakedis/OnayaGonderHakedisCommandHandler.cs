using BuildingBlocks.Application.Services;
using Modules.ProgressPayment.Application.Services;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnayaGonderHakedis
{
    public class OnayaGonderHakedisCommandHandler : IRequestHandler<OnayaGonderHakedisCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _kullanici;
        private readonly FiyatFarkiServisi _fiyatFarki;

        public OnayaGonderHakedisCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork, ICurrentUserService kullanici, FiyatFarkiServisi fiyatFarki)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
            _kullanici = kullanici;
            _fiyatFarki = fiyatFarki;
        }

        public async Task<Unit> Handle(OnayaGonderHakedisCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            await _fiyatFarki.HesaplaAsync(hakedis, cancellationToken); // gönderildiği andaki endekslerle kilitlenir
            hakedis.OnayaGonder(_kullanici.Onaylayan());

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
