using BuildingBlocks.Application.Services;
using Modules.ProgressPayment.Application.Services;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirKumulatifMiktarlar
{
    public class GirKumulatifMiktarlarCommandHandler : IRequestHandler<GirKumulatifMiktarlarCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly FiyatFarkiServisi _fiyatFarki;

        public GirKumulatifMiktarlarCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork, FiyatFarkiServisi fiyatFarki)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
            _fiyatFarki = fiyatFarki;
        }

        public async Task<Unit> Handle(GirKumulatifMiktarlarCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            foreach (var kalem in request.Kalemler)
                hakedis.KumulatifMiktarGir(kalem.HakedisKalemiId, kalem.KumulatifMiktar);
            await _fiyatFarki.HesaplaAsync(hakedis, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
