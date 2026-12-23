using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Features.Kapanis;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Features.Odemeler;

public record GetOdemeDosyasiQuery(Guid HakedisId) : IRequest<OdemeDosyasiDto>;

public class GetOdemeDosyasiQueryHandler(IHakedisRepository hakedisler, ISozlesmeRepository sozlesmeler, IOdemeTakibiRepository takipler)
    : IRequestHandler<GetOdemeDosyasiQuery, OdemeDosyasiDto>
{
    public async Task<OdemeDosyasiDto> Handle(GetOdemeDosyasiQuery request, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.OnayliBulAsync(request.HakedisId, cancellationToken);
        var kosullar = (await sozlesmeler.BulAsync(hakedis.SozlesmeId, cancellationToken)).OdemeKosullari;
        var takip = await takipler.GetByHakedisAsync(hakedis.Id, cancellationToken);
        var bugun = TurkiyeSaati.Bugun;
        var eksik = takip?.EksikBelgeler(kosullar.Belgeler, bugun) ?? kosullar.Belgeler;

        return new(hakedis.HesapProfili.Mod, OdemeOzetiDto.Olustur(hakedis, kosullar, takip, bugun),
            takip?.FaturaNo, takip?.FaturaTarihi, takip?.TahakkukTarihi,
            Enum.GetValues<OdemeBelgesi>().Select(b =>
            {
                var tarih = takip?.BelgeTarihi(b);
                return new OdemeBelgesiDto(b, kosullar.Belgeler.Contains(b), tarih, tarih is { } t && OdemeTakibi.SuresiGecti(b, t, bugun), eksik.Contains(b));
            }).Where(b => b.Aranan || b.Tarih is not null).ToList(),
            takip?.Odemeler.OrderBy(o => o.Sira).Select(o => new OdemeKaydiDto(o.Id, o.Tarih, o.Tutar, o.Aciklama)).ToList() ?? []);
    }
}

public record OdemeBelgeGirdisi(OdemeBelgesi Belge, DateOnly Tarih);

/// <summary>Fatura, tahakkuk ve belge tarihlerinin tamamını değiştirir; verilmeyen belge "alınmadı" sayılır.</summary>
public record KaydetOdemeBelgeleriCommand(
    Guid HakedisId, string? FaturaNo, DateOnly? FaturaTarihi, DateOnly? TahakkukTarihi, List<OdemeBelgeGirdisi> Belgeler) : ICommand<Unit>;

public class KaydetOdemeBelgeleriCommandValidator : AbstractValidator<KaydetOdemeBelgeleriCommand>
{
    public KaydetOdemeBelgeleriCommandValidator()
    {
        RuleFor(x => x.FaturaNo).MaximumLength(OdemeTakibi.FaturaNoMaxLength);
        RuleFor(x => x.FaturaTarihi).GelecekteOlmamali();
        RuleFor(x => x.TahakkukTarihi).GelecekteOlmamali();
        RuleFor(x => x.Belgeler).NotNull();
        RuleForEach(x => x.Belgeler).ChildRules(b => b.RuleFor(i => (DateOnly?)i.Tarih).GelecekteOlmamali().OverridePropertyName("Tarih"));
    }
}

public class KaydetOdemeBelgeleriCommandHandler(IHakedisRepository hakedisler, IOdemeTakibiRepository takipler, IUnitOfWork unitOfWork)
    : IRequestHandler<KaydetOdemeBelgeleriCommand, Unit>
{
    public async Task<Unit> Handle(KaydetOdemeBelgeleriCommand request, CancellationToken cancellationToken)
    {
        var takip = await takipler.BulVeyaAcAsync(await hakedisler.OnayliBulAsync(request.HakedisId, cancellationToken), cancellationToken);
        takip.BelgeleriBelirle(request.FaturaNo, request.FaturaTarihi, request.TahakkukTarihi, request.Belgeler.Select(b => new OdemeBelgeKaydi(b.Belge, b.Tarih)));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record EkleOdemeCommand(Guid HakedisId, DateOnly Tarih, decimal Tutar, string? Aciklama) : ICommand<Guid>;

public class EkleOdemeCommandValidator : AbstractValidator<EkleOdemeCommand>
{
    public EkleOdemeCommandValidator()
    {
        RuleFor(x => x.Tarih).NotEmpty();
        RuleFor(x => (DateOnly?)x.Tarih).GelecekteOlmamali().OverridePropertyName("Tarih");
        RuleFor(x => x.Tutar).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.Aciklama).MaximumLength(OdemeTakibi.AciklamaMaxLength);
    }
}

public class EkleOdemeCommandHandler(IHakedisRepository hakedisler, ISozlesmeRepository sozlesmeler, IOdemeTakibiRepository takipler, IUnitOfWork unitOfWork)
    : IRequestHandler<EkleOdemeCommand, Guid>
{
    public async Task<Guid> Handle(EkleOdemeCommand request, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.OnayliBulAsync(request.HakedisId, cancellationToken);
        var kosullar = (await sozlesmeler.BulAsync(hakedis.SozlesmeId, cancellationToken)).OdemeKosullari;
        var takip = await takipler.BulVeyaAcAsync(hakedis, cancellationToken);
        // Aynı anda iki ödeme girilirse (OdemeTakibiId, Sira) unique index ikincisini reddeder.
        var odeme = takip.OdemeEkle(hakedis.NetOdenecekTutar, kosullar.Belgeler, request.Tarih, request.Tutar, request.Aciklama);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return odeme.Id;
    }
}

public record SilOdemeCommand(Guid HakedisId, Guid OdemeId) : ICommand<Unit>;

public class SilOdemeCommandHandler(IOdemeTakibiRepository takipler, IUnitOfWork unitOfWork) : IRequestHandler<SilOdemeCommand, Unit>
{
    public async Task<Unit> Handle(SilOdemeCommand request, CancellationToken cancellationToken)
    {
        var takip = await takipler.GetByHakedisAsync(request.HakedisId, cancellationToken) ?? throw new NotFoundException(nameof(OdemeTakibi), request.HakedisId);
        takip.OdemeSil(request.OdemeId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record GetOdemeRaporuQuery : IRequest<OdemeRaporuDto>;

public class GetOdemeRaporuQueryHandler(IOdemeQueryRepository sorgular) : IRequestHandler<GetOdemeRaporuQuery, OdemeRaporuDto>
{
    public Task<OdemeRaporuDto> Handle(GetOdemeRaporuQuery request, CancellationToken cancellationToken) =>
        sorgular.GetRaporAsync(TurkiyeSaati.Bugun, cancellationToken);
}

internal static class OdemeUzantilari
{
    public static async Task<Hakedis> OnayliBulAsync(this IHakedisRepository hakedisler, Guid id, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.GetWithDetaylarAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Hakedis), id);
        hakedis.OnayliOlmali();
        return hakedis;
    }

    public static async Task<OdemeTakibi> BulVeyaAcAsync(this IOdemeTakibiRepository takipler, Hakedis hakedis, CancellationToken cancellationToken)
    {
        if (await takipler.GetByHakedisAsync(hakedis.Id, cancellationToken) is { } takip) return takip;
        var yeni = new OdemeTakibi(hakedis);
        takipler.Add(yeni);
        return yeni;
    }
}
