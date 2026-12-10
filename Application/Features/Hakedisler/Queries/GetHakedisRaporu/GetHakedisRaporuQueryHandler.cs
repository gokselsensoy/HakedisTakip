using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Hakedisler.DTOs;
using Domain.Entities.Hakedisler;
using MediatR;

namespace Application.Features.Hakedisler.Queries.GetHakedisRaporu
{
    public class GetHakedisRaporuQueryHandler : IRequestHandler<GetHakedisRaporuQuery, RaporDosyasi>
    {
        private readonly IHakedisQueryRepository _queryRepository;
        private readonly IEnumerable<IHakedisRaporuOlusturucu> _olusturucular;

        public GetHakedisRaporuQueryHandler(
            IHakedisQueryRepository queryRepository,
            IEnumerable<IHakedisRaporuOlusturucu> olusturucular)
        {
            _queryRepository = queryRepository;
            _olusturucular = olusturucular;
        }

        public async Task<RaporDosyasi> Handle(GetHakedisRaporuQuery request, CancellationToken cancellationToken)
        {
            var veri = await _queryRepository.GetRaporVerisiAsync(request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.Id);

            var olusturucu = _olusturucular.SingleOrDefault(o => o.Format == request.Format)
                ?? throw new InvalidOperationException($"'{request.Format}' formatı için rapor oluşturucu kayıtlı değil.");

            return olusturucu.Olustur(veri);
        }
    }
}
