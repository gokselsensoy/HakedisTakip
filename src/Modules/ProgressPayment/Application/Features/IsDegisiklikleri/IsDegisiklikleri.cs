using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Features.IsDegisiklikleri;

public record IsDegisikligiSatiriDto(string PozNo, string Tanim, string Birim, decimal MiktarFarki, decimal BirimFiyat, decimal Tutar, bool YeniPoz);

/// <param name="SonrakiBedel">Taslakta: onaylanırsa oluşacak sözleşme bedeli. Onaylanmışta null.</param>
/// <param name="SonrakiArtisOrani">Taslakta: onaylanırsa ilk bedele göre toplam artış oranı.</param>
/// <param name="LimitAsiliyor">Taslak bu haliyle sözleşmedeki iş artışı sınırını aşar ve onaylanamaz.</param>
/// <param name="EkTeminatTutari">Kamuda iş artışı için yükleniciden alınması gereken %6 ek kesin teminat (bilgi amaçlı).</param>
public record IsDegisikligiDto(
    Guid Id, Guid SozlesmeId, int No, DateOnly Tarih, string Gerekce, IsDegisikligiDurumu Durum, string? KaynakRef, decimal NetTutar,
    decimal? SonrakiBedel, decimal? SonrakiArtisOrani, bool LimitAsiliyor, decimal EkTeminatTutari, List<IsDegisikligiSatiriDto> Satirlar);

/// <summary>Birim fiyat verilmezse: sözleşmedeki pozda sözleşme fiyatı kullanılır, yeni pozda taslak fiyat bekler (0).</summary>
public record IsDegisikligiSatirGirdisi(string PozNo, string? Tanim, string? Birim, decimal MiktarFarki, decimal? BirimFiyat);

public record CreateIsDegisikligiCommand(
    Guid SozlesmeId, DateOnly Tarih, string Gerekce, List<IsDegisikligiSatirGirdisi> Satirlar, string? KaynakRef = null) : ICommand<Guid>;

public class CreateIsDegisikligiCommandValidator : AbstractValidator<CreateIsDegisikligiCommand>
{
    public CreateIsDegisikligiCommandValidator()
    {
        RuleFor(x => x.SozlesmeId).NotEmpty();
        RuleFor(x => x.Tarih).NotEmpty();
        RuleFor(x => x.Gerekce).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Satirlar).NotEmpty();
        RuleForEach(x => x.Satirlar).SetValidator(new IsDegisikligiSatirValidator());
    }
}

public class IsDegisikligiSatirValidator : AbstractValidator<IsDegisikligiSatirGirdisi>
{
    public IsDegisikligiSatirValidator()
    {
        RuleFor(i => i.PozNo).NotEmpty().MaximumLength(50);
        RuleFor(i => i.Tanim).MaximumLength(500);
        RuleFor(i => i.Birim).MaximumLength(20);
        RuleFor(i => i.MiktarFarki).NotEqual(0);
        RuleFor(i => i.BirimFiyat).GreaterThanOrEqualTo(0);
    }
}

public class CreateIsDegisikligiCommandHandler(ISozlesmeRepository sozlesmeler, IIsDegisikligiRepository degisiklikler, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateIsDegisikligiCommand, Guid>
{
    public async Task<Guid> Handle(CreateIsDegisikligiCommand request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        if (sozlesme.Durum != SozlesmeDurumu.Aktif)
            throw new DomainException("İş değişikliği yalnız aktif sözleşmede açılır.", DomainErrorCodes.SozlesmeAktifDegil);
        if (request.KaynakRef is { } kaynak && await degisiklikler.KaynakVarMiAsync(kaynak, cancellationToken))
            throw new DomainException("Bu kaynaktan iş değişikliği zaten açılmış.", BuildingBlocks.Application.Common.ApplicationErrorCodes.KayitZatenVar);

        var degisiklik = new IsDegisikligi(sozlesme.Id, await degisiklikler.SonNoAsync(sozlesme.Id, cancellationToken) + 1,
            request.Tarih, request.Gerekce, request.KaynakRef);
        IsDegisikligiSatirlari.Ekle(degisiklik, sozlesme, request.Satirlar);
        degisiklikler.Add(degisiklik);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return degisiklik.Id;
    }
}

/// <summary>Taslağın satırlarını değiştirir (ör. yeni poza birim fiyat verildiğinde).</summary>
public record GuncelleIsDegisikligiCommand(Guid Id, List<IsDegisikligiSatirGirdisi> Satirlar) : ICommand<Unit>;

public class GuncelleIsDegisikligiCommandValidator : AbstractValidator<GuncelleIsDegisikligiCommand>
{
    public GuncelleIsDegisikligiCommandValidator()
    {
        RuleFor(x => x.Satirlar).NotEmpty();
        RuleForEach(x => x.Satirlar).SetValidator(new IsDegisikligiSatirValidator());
    }
}

public class GuncelleIsDegisikligiCommandHandler(ISozlesmeRepository sozlesmeler, IIsDegisikligiRepository degisiklikler, IUnitOfWork unitOfWork)
    : IRequestHandler<GuncelleIsDegisikligiCommand, Unit>
{
    public async Task<Unit> Handle(GuncelleIsDegisikligiCommand request, CancellationToken cancellationToken)
    {
        var degisiklik = await degisiklikler.BulAsync(request.Id, cancellationToken);
        var sozlesme = await sozlesmeler.BulAsync(degisiklik.SozlesmeId, cancellationToken);
        degisiklik.SatirlariTemizle();
        IsDegisikligiSatirlari.Ekle(degisiklik, sozlesme, request.Satirlar);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record SilIsDegisikligiCommand(Guid Id) : ICommand<Unit>;

public class SilIsDegisikligiCommandHandler(IIsDegisikligiRepository degisiklikler, IUnitOfWork unitOfWork) : IRequestHandler<SilIsDegisikligiCommand, Unit>
{
    public async Task<Unit> Handle(SilIsDegisikligiCommand request, CancellationToken cancellationToken)
    {
        var degisiklik = await degisiklikler.BulAsync(request.Id, cancellationToken);
        degisiklik.TaslakOlmali();
        degisiklikler.Delete(degisiklik);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Değişikliği sözleşmeye uygular ve varsa taslak hakedişe yansıtır.</summary>
public record OnaylaIsDegisikligiCommand(Guid Id) : ICommand<Unit>;

public class OnaylaIsDegisikligiCommandHandler(
    ISozlesmeRepository sozlesmeler, IIsDegisikligiRepository degisiklikler, IHakedisRepository hakedisler, IUnitOfWork unitOfWork)
    : IRequestHandler<OnaylaIsDegisikligiCommand, Unit>
{
    public async Task<Unit> Handle(OnaylaIsDegisikligiCommand request, CancellationToken cancellationToken)
    {
        var degisiklik = await degisiklikler.BulAsync(request.Id, cancellationToken);
        var sozlesme = await sozlesmeler.BulAsync(degisiklik.SozlesmeId, cancellationToken);
        var sonHakedis = await hakedisler.GetSonHakedisAsync(sozlesme.Id, cancellationToken);

        if (sonHakedis is { Kesin: true, Durum: not HakedisDurumu.Taslak })
            throw new DomainException("Kesin hakedişi yapılan sözleşmenin miktarları değiştirilemez.", DomainErrorCodes.SozlesmeKapandi);
        sozlesme.DegisiklikUygula(degisiklik, sonHakedis?.Kalemler.ToDictionary(k => k.SozlesmeKalemiId, k => k.KumulatifMiktar) ?? []);
        // Onaydaki hakediş eski sözleşme miktarlarıyla onaylanır; değişiklik bir sonrakinde görünür.
        if (sonHakedis?.Durum == HakedisDurumu.Taslak) sonHakedis.SozlesmeyiYansit(sozlesme);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public record GetIsDegisiklikleriQuery(Guid SozlesmeId) : IRequest<List<IsDegisikligiDto>>;

public class GetIsDegisiklikleriQueryHandler(ISozlesmeRepository sozlesmeler, IYardimciQueryRepository sorgular)
    : IRequestHandler<GetIsDegisiklikleriQuery, List<IsDegisikligiDto>>
{
    private const decimal EkTeminatOrani = 0.06m;

    public async Task<List<IsDegisikligiDto>> Handle(GetIsDegisiklikleriQuery request, CancellationToken cancellationToken)
    {
        var sozlesme = await sozlesmeler.BulAsync(request.SozlesmeId, cancellationToken);
        var pozlar = sozlesme.Kalemler.Select(k => k.PozNo).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (await sorgular.GetIsDegisiklikleriAsync(request.SozlesmeId, cancellationToken)).Select(d =>
        {
            var taslak = d.Durum == IsDegisikligiDurumu.Taslak;
            decimal? bedel = taslak ? sozlesme.SozlesmeBedeli + d.NetTutar : null;
            decimal? oran = taslak && sozlesme.IlkSozlesmeBedeli > 0 ? bedel / sozlesme.IlkSozlesmeBedeli - 1 : null;
            var limit = sozlesme.HesapProfili.IsArtisiLimitOrani;
            return new IsDegisikligiDto(d.Id, d.SozlesmeId, d.No, d.Tarih, d.Gerekce, d.Durum, d.KaynakRef, d.NetTutar,
                bedel, oran is { } o ? Math.Round(o, 4) : null, limit > 0 && d.NetTutar > 0 && oran > limit,
                sozlesme.HesapProfili.Mod == HesapModu.Kamu && d.NetTutar > 0
                    ? Domain.Common.ParaHesabi.Yuvarla(d.NetTutar * EkTeminatOrani) : 0,
                d.Satirlar.OrderBy(s => s.PozNo)
                    .Select(s => new IsDegisikligiSatiriDto(s.PozNo, s.Tanim, s.Birim, s.MiktarFarki, s.BirimFiyat, s.Tutar, taslak && !pozlar.Contains(s.PozNo)))
                    .ToList());
        }).ToList();
    }
}

internal static class IsDegisikligiSatirlari
{
    public static async Task<IsDegisikligi> BulAsync(this IIsDegisikligiRepository repository, Guid id, CancellationToken cancellationToken) =>
        await repository.GetWithSatirlarAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(IsDegisikligi), id);

    /// <summary>Sözleşmedeki pozun tanım, birim ve fiyatı sözleşmeden alınır; istemcinin gönderdiği fiyata güvenilmez.</summary>
    public static void Ekle(IsDegisikligi degisiklik, Sozlesme sozlesme, IEnumerable<IsDegisikligiSatirGirdisi> satirlar)
    {
        foreach (var s in satirlar)
        {
            var kalem = sozlesme.Kalemler.FirstOrDefault(k => string.Equals(k.PozNo, s.PozNo.Trim(), StringComparison.OrdinalIgnoreCase));
            if (kalem is not null) degisiklik.SatirEkle(kalem.PozNo, kalem.Tanim, kalem.Birim, s.MiktarFarki, kalem.BirimFiyat);
            else degisiklik.SatirEkle(s.PozNo, s.Tanim ?? "", s.Birim ?? "", s.MiktarFarki, s.BirimFiyat ?? 0);
        }
    }
}
