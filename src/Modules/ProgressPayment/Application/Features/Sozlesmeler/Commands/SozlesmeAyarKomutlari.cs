using Modules.ProgressPayment.Application.Features.Sozlesmeler.Mappings;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Endeksler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Repositories;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;

/// <summary>Fiyat farkı hükümlerini belirler; Ayar null ise kaldırır. Yalnız taslak sözleşmede.</summary>
public record BelirleFiyatFarkiCommand(Guid SozlesmeId, FiyatFarkiAyariDto? Ayar) : ICommand<Unit>;

public class BelirleFiyatFarkiCommandValidator : AbstractValidator<BelirleFiyatFarkiCommand>
{
    public BelirleFiyatFarkiCommandValidator() => When(x => x.Ayar is not null, () =>
    {
        RuleFor(x => x.Ayar!.Bilesenler).NotEmpty().Must(b => b.Count <= 40);
        RuleForEach(x => x.Ayar!.Bilesenler).ChildRules(b =>
        {
            b.RuleFor(i => i.Grup).IsInEnum();
            b.RuleFor(i => i.EndeksKodu).NotEmpty().MaximumLength(EndeksDegeri.KodMaxLength);
            b.RuleFor(i => i.Agirlik).PrecisionScale(5, 4, true).WithMessage("Katsayı en fazla dört ondalık haneli olabilir.");
        });
    });
}

public class BelirleFiyatFarkiCommandHandler(ISozlesmeRepository sozlesmeler, IUnitOfWork unitOfWork) : IRequestHandler<BelirleFiyatFarkiCommand, Unit>
{
    public async Task<Unit> Handle(BelirleFiyatFarkiCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        sozlesme.FiyatFarkiBelirle(request.Ayar?.ToDomain());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Aylık iş programını değiştirir (süre uzatımında aktif sözleşmede de yapılabilir).</summary>
public record BelirleIsProgramiCommand(Guid SozlesmeId, List<IsProgramiAyiDto> Aylar) : ICommand<Unit>;

public class BelirleIsProgramiCommandValidator : AbstractValidator<BelirleIsProgramiCommand>
{
    public BelirleIsProgramiCommandValidator() => RuleFor(x => x.Aylar).NotNull().Must(a => a.Count <= 240);
}

public class BelirleIsProgramiCommandHandler(ISozlesmeRepository sozlesmeler, IUnitOfWork unitOfWork) : IRequestHandler<BelirleIsProgramiCommand, Unit>
{
    public async Task<Unit> Handle(BelirleIsProgramiCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        sozlesme.IsProgramiBelirle(request.Aylar.Select(a => new IsProgramiAyi(a.Ay, a.Tutar)));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record BelirleOnayAsamalariCommand(Guid SozlesmeId, List<OnayAsamasi> Asamalar) : ICommand<Unit>;

public class BelirleOnayAsamalariCommandValidator : AbstractValidator<BelirleOnayAsamalariCommand>
{
    public BelirleOnayAsamalariCommandValidator() => RuleFor(x => x.Asamalar).NotEmpty();
}

public class BelirleOnayAsamalariCommandHandler(ISozlesmeRepository sozlesmeler, IUnitOfWork unitOfWork) : IRequestHandler<BelirleOnayAsamalariCommand, Unit>
{
    public async Task<Unit> Handle(BelirleOnayAsamalariCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        sozlesme.OnayAsamalariBelirle(request.Asamalar);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Dosyadan okunup kullanıcının onayladığı kalemleri tek işlemde ekler; biri hatalıysa hiçbiri eklenmez.</summary>
public record EkleSozlesmeKalemleriCommand(Guid SozlesmeId, List<YeniKalemDto> Kalemler) : ICommand<int>;

public class EkleSozlesmeKalemleriCommandValidator : AbstractValidator<EkleSozlesmeKalemleriCommand>
{
    public EkleSozlesmeKalemleriCommandValidator()
    {
        RuleFor(x => x.Kalemler).NotEmpty().Must(k => k.Count <= 5000).WithMessage("Bir seferde en fazla 5.000 kalem eklenebilir.");
        RuleForEach(x => x.Kalemler).ChildRules(k =>
        {
            k.RuleFor(i => i.PozNo).NotEmpty().MaximumLength(50);
            k.RuleFor(i => i.Tanim).NotEmpty().MaximumLength(500);
            k.RuleFor(i => i.Birim).NotEmpty().MaximumLength(20);
            k.RuleFor(i => i.Miktar).GreaterThan(0);
            k.RuleFor(i => i.BirimFiyat).GreaterThan(0);
        });
    }
}

public class EkleSozlesmeKalemleriCommandHandler(ISozlesmeRepository sozlesmeler, IUnitOfWork unitOfWork) : IRequestHandler<EkleSozlesmeKalemleriCommand, int>
{
    public async Task<int> Handle(EkleSozlesmeKalemleriCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        foreach (var k in request.Kalemler) sozlesme.KalemEkle(k.PozNo, k.Tanim, k.Birim, k.Miktar, k.BirimFiyat);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return request.Kalemler.Count;
    }
}

internal static class SozlesmeRepositoryExtensions
{
    public static async Task<Sozlesme> BulAsync(this ISozlesmeRepository repository, Guid id, CancellationToken cancellationToken) =>
        await repository.GetWithKalemlerAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Sozlesme), id);
}
