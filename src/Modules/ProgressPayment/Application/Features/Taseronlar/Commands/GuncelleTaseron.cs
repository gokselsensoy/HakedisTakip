using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Commands;

/// <summary>Taşeronun iletişim ve fatura bilgilerini günceller. Vergi no kaydın kimliğidir, değişmez.</summary>
public record GuncelleTaseronCommand(
    Guid Id, string Unvan, string? YetkiliKisi, string? Telefon, string? Eposta,
    string? VergiDairesi, string? Adres, string? Ilce, string? Il) : ICommand<Unit>;

public class GuncelleTaseronCommandValidator : AbstractValidator<GuncelleTaseronCommand>
{
    public GuncelleTaseronCommandValidator()
    {
        RuleFor(x => x.Unvan).NotEmpty().MaximumLength(250);
        RuleFor(x => x.YetkiliKisi).MaximumLength(150);
        RuleFor(x => x.Telefon).MaximumLength(30);
        RuleFor(x => x.Eposta).MaximumLength(150).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Eposta));
        RuleFor(x => x.VergiDairesi).MaximumLength(100);
        RuleFor(x => x.Adres).MaximumLength(300);
        RuleFor(x => x.Ilce).MaximumLength(60);
        RuleFor(x => x.Il).MaximumLength(60);
    }
}

public class GuncelleTaseronCommandHandler(ITaseronRepository taseronlar, IUnitOfWork unitOfWork) : IRequestHandler<GuncelleTaseronCommand, Unit>
{
    public async Task<Unit> Handle(GuncelleTaseronCommand r, CancellationToken cancellationToken)
    {
        var taseron = await taseronlar.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(Taseron), r.Id);
        taseron.Guncelle(r.Unvan, r.YetkiliKisi, r.Telefon, r.Eposta, r.VergiDairesi, r.Adres, r.Ilce, r.Il);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
