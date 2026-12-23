using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.Repositories;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Application.Features.Kapanis;

public record OdemeKosullariDto(int VadeGun, decimal GeciciKabulIadeOrani, List<OdemeBelgesi> Belgeler);
public record TeminatSatiriDto(TeminatTuru Tur, decimal Kesilen, decimal Serbest, decimal IadeEdilen, decimal Bakiye, decimal IadeEdilebilir, string? Bekleyen);
public record TeminatIadesiDto(Guid Id, int No, TeminatTuru Tur, decimal Tutar, DateOnly Tarih, string? Aciklama);

/// <param name="Kapandi">Kesin hakediş onaylandı: yeni hakediş ve iş değişikliği yapılamaz.</param>
public record KapanisDto(
    OdemeKosullariDto OdemeKosullari, KabulTarihleri KabulTarihleri, bool KesinHakedisAcilabilir, bool Kapandi,
    List<TeminatSatiriDto> Teminatlar, List<TeminatIadesiDto> Iadeler);

public record GetKapanisQuery(Guid SozlesmeId) : IRequest<KapanisDto>;

public class GetKapanisQueryHandler(ISozlesmeRepository sozlesmeler, KapanisServisi servis) : IRequestHandler<GetKapanisQuery, KapanisDto>
{
    public async Task<KapanisDto> Handle(GetKapanisQuery request, CancellationToken cancellationToken)
    {
        var s = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        var durum = await servis.YukleAsync(s, cancellationToken);
        return new(
            new(s.OdemeKosullari.VadeGun, s.OdemeKosullari.GeciciKabulIadeOrani, s.OdemeKosullari.Belgeler.ToList()),
            s.KabulTarihleri, s.KesinHakedisAcilabilir, durum.Kapandi,
            durum.Defter(s).Select(t => new TeminatSatiriDto(t.Tur, t.Kesilen, t.Serbest, t.IadeEdilen, t.Bakiye, t.IadeEdilebilir, t.Bekleyen)).ToList(),
            durum.Iadeler.OrderBy(i => i.No).Select(i => new TeminatIadesiDto(i.Id, i.No, i.Tur, i.Tutar, i.Tarih, i.Aciklama)).ToList());
    }
}

public record BelirleOdemeKosullariCommand(Guid SozlesmeId, OdemeKosullariDto Kosullar) : ICommand<Unit>;

public class BelirleOdemeKosullariCommandValidator : AbstractValidator<BelirleOdemeKosullariCommand>
{
    public BelirleOdemeKosullariCommandValidator()
    {
        RuleFor(x => x.Kosullar.VadeGun).InclusiveBetween(1, 365);
        RuleFor(x => x.Kosullar.GeciciKabulIadeOrani).InclusiveBetween(0, 1).PrecisionScale(5, 4, true);
        RuleFor(x => x.Kosullar.Belgeler).NotNull();
        RuleForEach(x => x.Kosullar.Belgeler).IsInEnum();
    }
}

public class BelirleOdemeKosullariCommandHandler(ISozlesmeRepository sozlesmeler, KapanisServisi servis, IUnitOfWork unitOfWork)
    : IRequestHandler<BelirleOdemeKosullariCommand, Unit>
{
    public async Task<Unit> Handle(BelirleOdemeKosullariCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        var k = request.Kosullar;
        sozlesme.OdemeKosullariBelirle(new(k.VadeGun, k.GeciciKabulIadeOrani, k.Belgeler));
        (await servis.YukleAsync(sozlesme, cancellationToken)).TutarliOlmali(sozlesme);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record BelirleKabulTarihleriCommand(Guid SozlesmeId, KabulTarihleri Tarihler) : ICommand<Unit>;

public class BelirleKabulTarihleriCommandValidator : AbstractValidator<BelirleKabulTarihleriCommand>
{
    public BelirleKabulTarihleriCommandValidator()
    {
        RuleFor(x => x.Tarihler).NotNull();
        RuleFor(x => x.Tarihler.GeciciKabul).GelecekteOlmamali();
        RuleFor(x => x.Tarihler.KesinHesapOnay).GelecekteOlmamali();
        RuleFor(x => x.Tarihler.SgkIlisiksizlik).GelecekteOlmamali();
        RuleFor(x => x.Tarihler.KesinKabul).GelecekteOlmamali();
    }
}

public class BelirleKabulTarihleriCommandHandler(ISozlesmeRepository sozlesmeler, KapanisServisi servis, IUnitOfWork unitOfWork)
    : IRequestHandler<BelirleKabulTarihleriCommand, Unit>
{
    public async Task<Unit> Handle(BelirleKabulTarihleriCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        sozlesme.KabulTarihleriBelirle(request.Tarihler);
        (await servis.YukleAsync(sozlesme, cancellationToken)).TutarliOlmali(sozlesme);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record EkleTeminatIadesiCommand(Guid SozlesmeId, TeminatTuru Tur, decimal Tutar, DateOnly Tarih, string? Aciklama) : ICommand<Guid>;

public class EkleTeminatIadesiCommandValidator : AbstractValidator<EkleTeminatIadesiCommand>
{
    public EkleTeminatIadesiCommandValidator()
    {
        RuleFor(x => x.Tur).IsInEnum();
        RuleFor(x => x.Tutar).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.Tarih).NotEmpty();
        RuleFor(x => (DateOnly?)x.Tarih).GelecekteOlmamali().OverridePropertyName("Tarih");
        RuleFor(x => x.Aciklama).MaximumLength(TeminatIadesi.AciklamaMaxLength);
    }
}

public class EkleTeminatIadesiCommandHandler(
    ISozlesmeRepository sozlesmeler, ITeminatIadesiRepository iadeler, KapanisServisi servis, IUnitOfWork unitOfWork)
    : IRequestHandler<EkleTeminatIadesiCommand, Guid>
{
    public async Task<Guid> Handle(EkleTeminatIadesiCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        var durum = await servis.YukleAsync(sozlesme, cancellationToken);
        // Aynı anda iki iade istenirse (SozlesmeId, No) unique index ikincisini reddeder.
        var iade = new TeminatIadesi(sozlesme.Id, durum.Iadeler.Select(i => i.No).DefaultIfEmpty().Max() + 1,
            request.Tur, request.Tutar, request.Tarih, request.Aciklama, durum.Defter(sozlesme));
        iadeler.Add(iade);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return iade.Id;
    }
}

public record SilTeminatIadesiCommand(Guid SozlesmeId, Guid IadeId) : ICommand<Unit>;

public class SilTeminatIadesiCommandHandler(ITeminatIadesiRepository iadeler, IUnitOfWork unitOfWork) : IRequestHandler<SilTeminatIadesiCommand, Unit>
{
    public async Task<Unit> Handle(SilTeminatIadesiCommand request, CancellationToken cancellationToken)
    {
        var iade = (await iadeler.GetSozlesmeIadeleriAsync(request.SozlesmeId, cancellationToken)).FirstOrDefault(i => i.Id == request.IadeId)
            ?? throw new NotFoundException(nameof(TeminatIadesi), request.IadeId);
        iadeler.Delete(iade);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Sözleşmenin onaylı hakedişlerinden ve iadelerinden kapanış durumunu kurar.</summary>
public class KapanisServisi(IHakedisRepository hakedisler, ITeminatIadesiRepository iadeler)
{
    public async Task<KapanisDurumu> YukleAsync(Sozlesme sozlesme, CancellationToken cancellationToken) =>
        new(await hakedisler.GetSozlesmeHakedisleriAsync(sozlesme.Id, cancellationToken),
            await iadeler.GetSozlesmeIadeleriAsync(sozlesme.Id, cancellationToken));
}

public record KapanisDurumu(List<Domain.Entities.Hakedisler.Hakedis> Hakedisler, List<TeminatIadesi> Iadeler)
{
    public bool Kapandi => Hakedisler.Any(h => h is { Kesin: true, Durum: HakedisDurumu.Onaylandi });

    public IReadOnlyList<TeminatSatiri> Defter(Sozlesme s) => TeminatDefteri.Hesapla(s.HesapProfili.Mod, s.OdemeKosullari, s.KabulTarihleri,
        Hakedisler.Where(h => h.Durum == HakedisDurumu.Onaylandi).Select(h => h.Icmal), Iadeler.Select(i => (i.Tur, i.Tutar)));

    /// <summary>Değişen tarih veya oran, dayanarak yapılmış iadeyi ya da açılmış kesin hakedişi boşa çıkarmamalı.</summary>
    public void TutarliOlmali(Sozlesme s)
    {
        if (Hakedisler.Any(h => (h.Kesin && !s.KesinHakedisAcilabilir) || (h.TeminatKesilmez && s.KesinKabulTarihi is null)))
            throw new DomainException("Kesin hakediş bu tarihlere dayanıyor.", DomainErrorCodes.KabulTarihiKullanildi);
        if (Iadeler.Count > 0 && Defter(s).Any(t => t.IadeEdilen > t.Serbest))
            throw new DomainException("Yapılmış teminat iadesi bu bilgiye dayanıyor.", DomainErrorCodes.KabulTarihiKullanildi);
    }
}

internal static class TarihKurallari
{
    public static IRuleBuilderOptions<T, DateOnly?> GelecekteOlmamali<T>(this IRuleBuilder<T, DateOnly?> kural) =>
        kural.Must(t => t is null || t <= TurkiyeSaati.Bugun).WithMessage("Tarih gelecekte olamaz.");
}
