using BuildingBlocks.Application.Services;
using Modules.ProgressPayment.Application.Services;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis
{
    public class CreateHakedisCommandHandler : IRequestHandler<CreateHakedisCommand, Guid>
    {
        private readonly ISozlesmeRepository _sozlesmeRepository;
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly FiyatFarkiServisi _fiyatFarki;

        public CreateHakedisCommandHandler(
            ISozlesmeRepository sozlesmeRepository,
            IHakedisRepository hakedisRepository,
            IUnitOfWork unitOfWork,
            FiyatFarkiServisi fiyatFarki)
        {
            _sozlesmeRepository = sozlesmeRepository;
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
            _fiyatFarki = fiyatFarki;
        }

        public async Task<Guid> Handle(CreateHakedisCommand request, CancellationToken cancellationToken)
        {
            var sozlesme = await _sozlesmeRepository.GetWithKalemlerAsync(request.SozlesmeId, cancellationToken)
                ?? throw new NotFoundException(nameof(Sozlesme), request.SozlesmeId);

            var oncekiHakedis = await _hakedisRepository.GetSonHakedisAsync(sozlesme.Id, cancellationToken);

            // Tüm kurallar (sözleşme aktif mi, önceki onaylı mı, dönem tarihleri) aggregate içinde.
            // Aynı anda iki istek gelirse (SozlesmeId, DonemNo) unique index ikincisini reddeder.
            var hakedis = Hakedis.Olustur(sozlesme, oncekiHakedis, request.DonemBaslangic, request.DonemBitis, request.Kesin);

            await _fiyatFarki.HesaplaAsync(hakedis, cancellationToken); // önceki dönemlerin bekleyen farkları
            _hakedisRepository.Add(hakedis);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return hakedis.Id;
        }
    }
}
