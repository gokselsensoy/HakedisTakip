using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirGecikmeGunu
{
    /// <summary>Bu dönemde cezalandırılacak gecikme gününü girer; ceza sözleşmedeki günlük orana göre hesaplanır.</summary>
    public record GirGecikmeGunuCommand : ICommand<Unit>
    {
        /// <summary>Route'tan doldurulur.</summary>
        public Guid HakedisId { get; init; }
        public int Gun { get; init; }
    }

    public class GirGecikmeGunuCommandValidator : AbstractValidator<GirGecikmeGunuCommand>
    {
        public GirGecikmeGunuCommandValidator()
        {
            RuleFor(x => x.HakedisId).NotEmpty();
            RuleFor(x => x.Gun).InclusiveBetween(0, 3650);
        }
    }

    public class GirGecikmeGunuCommandHandler : IRequestHandler<GirGecikmeGunuCommand, Unit>
    {
        private readonly IHakedisRepository _hakedisRepository;
        private readonly IUnitOfWork _unitOfWork;

        public GirGecikmeGunuCommandHandler(IHakedisRepository hakedisRepository, IUnitOfWork unitOfWork)
        {
            _hakedisRepository = hakedisRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(GirGecikmeGunuCommand request, CancellationToken cancellationToken)
        {
            var hakedis = await _hakedisRepository.GetWithDetaylarAsync(request.HakedisId, cancellationToken)
                ?? throw new NotFoundException(nameof(Hakedis), request.HakedisId);

            hakedis.GecikmeGunuGir(request.Gun);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }
}
