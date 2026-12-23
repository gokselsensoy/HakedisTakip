using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands;

/// <summary>Kalemin metraj cetvelini gönderilen satırlarla değiştirir; kalemin bu dönem miktarı satırların toplamı olur.</summary>
public record KaydetMetrajCommand(Guid HakedisId, Guid HakedisKalemiId, List<MetrajGirdisi> Satirlar) : ICommand<Unit>;

public class KaydetMetrajCommandValidator : AbstractValidator<KaydetMetrajCommand>
{
    public KaydetMetrajCommandValidator()
    {
        RuleFor(x => x.Satirlar).NotNull().Must(s => s.Count <= 5000).WithMessage("Bir kaleme en fazla 5.000 metraj satırı girilebilir.");
        RuleForEach(x => x.Satirlar).ChildRules(s =>
        {
            s.RuleFor(i => i.Aciklama).NotEmpty().MaximumLength(300);
            s.RuleFor(i => i.Kaynak).IsInEnum();
            s.RuleFor(i => i.KaynakRef).MaximumLength(200);
        });
    }
}

public class KaydetMetrajCommandHandler(IHakedisRepository hakedisler, FiyatFarkiServisi fiyatFarki, IUnitOfWork unitOfWork)
    : IRequestHandler<KaydetMetrajCommand, Unit>
{
    public async Task<Unit> Handle(KaydetMetrajCommand request, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.BulAsync(request.HakedisId, cancellationToken);
        hakedis.MetrajKaydet(request.HakedisKalemiId, request.Satirlar);
        await fiyatFarki.HesaplaAsync(hakedis, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Fiyat farkını güncel endekslerle yeniden hesaplar (endeks sonradan girildiğinde).</summary>
public record HesaplaFiyatFarkiCommand(Guid HakedisId) : ICommand<Unit>;

public class HesaplaFiyatFarkiCommandHandler(IHakedisRepository hakedisler, FiyatFarkiServisi fiyatFarki, IUnitOfWork unitOfWork)
    : IRequestHandler<HesaplaFiyatFarkiCommand, Unit>
{
    public async Task<Unit> Handle(HesaplaFiyatFarkiCommand request, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.BulAsync(request.HakedisId, cancellationToken);
        await fiyatFarki.HesaplaAsync(hakedis, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Depoya yazılmış dosyayı hakedişe bağlar. İçerik özeti (SHA-256) denetim kaydına da girer.</summary>
public record EkleEkDosyaCommand(
    Guid HakedisId, Guid? HakedisKalemiId, Guid? KesintiId, EkDosyaTuru Tur,
    string Ad, string IcerikTuru, long Boyut, string Sha256, string DepoAnahtari) : ICommand<Guid>;

public class EkleEkDosyaCommandValidator : AbstractValidator<EkleEkDosyaCommand>
{
    public EkleEkDosyaCommandValidator()
    {
        RuleFor(x => x.Ad).NotEmpty().MaximumLength(EkDosya.AdMaxLength);
        RuleFor(x => x.Tur).IsInEnum();
        RuleFor(x => x.Boyut).GreaterThan(0).WithMessage("Dosya boş.");
    }
}

public class EkleEkDosyaCommandHandler(IHakedisRepository hakedisler, IEkDosyaRepository dosyalar, IUnitOfWork unitOfWork)
    : IRequestHandler<EkleEkDosyaCommand, Guid>
{
    public const int HakedisBasinaSinir = 50;

    public async Task<Guid> Handle(EkleEkDosyaCommand r, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.BulAsync(r.HakedisId, cancellationToken);
        hakedis.TaslakOlmali();
        if (r.HakedisKalemiId is { } kalem && hakedis.Kalemler.All(k => k.Id != kalem)) throw new NotFoundException(nameof(HakedisKalemi), kalem);
        if (r.KesintiId is { } kesinti && hakedis.Kesintiler.All(k => k.Id != kesinti)) throw new NotFoundException(nameof(HakedisKesintisi), kesinti);
        if (await dosyalar.SayAsync(hakedis.Id, cancellationToken) >= HakedisBasinaSinir)
            throw new DomainException($"Bir hakedişe en fazla {HakedisBasinaSinir} dosya eklenebilir.", DomainErrorCodes.EkDosyaSiniri);

        var dosya = new EkDosya(r.DepoAnahtari, hakedis.Id, r.HakedisKalemiId, r.KesintiId, r.Tur, r.Ad.Trim(), r.IcerikTuru, r.Boyut, r.Sha256);
        dosyalar.Add(dosya);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dosya.Id;
    }
}

/// <summary>Taslak hakedişten dosyayı kaldırır. Dönen depo anahtarını çağıran, işlem kaydedildikten sonra depodan siler.</summary>
public record SilEkDosyaCommand(Guid HakedisId, Guid EkDosyaId) : ICommand<string>;

public class SilEkDosyaCommandHandler(IHakedisRepository hakedisler, IEkDosyaRepository dosyalar, IUnitOfWork unitOfWork)
    : IRequestHandler<SilEkDosyaCommand, string>
{
    public async Task<string> Handle(SilEkDosyaCommand request, CancellationToken cancellationToken)
    {
        (await hakedisler.BulAsync(request.HakedisId, cancellationToken)).TaslakOlmali();
        var dosya = await dosyalar.GetByIdAsync(request.EkDosyaId, cancellationToken);
        if (dosya is null || dosya.HakedisId != request.HakedisId) throw new NotFoundException(nameof(EkDosya), request.EkDosyaId);
        dosyalar.Delete(dosya);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dosya.DepoAnahtari;
    }
}

internal static class HakedisRepositoryExtensions
{
    public static async Task<Hakedis> BulAsync(this IHakedisRepository repository, Guid id, CancellationToken cancellationToken) =>
        await repository.GetWithDetaylarAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Hakedis), id);
}
