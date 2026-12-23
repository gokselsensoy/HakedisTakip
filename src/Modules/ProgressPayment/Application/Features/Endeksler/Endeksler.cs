using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Domain.Entities.Endeksler;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Features.Endeksler;

public record EndeksDto(Guid Id, string Kod, DateOnly Ay, decimal Deger);

public record EndeksSatiri(string Kod, DateOnly Ay, decimal Deger);

/// <summary>Endeks değerlerini ekler; aynı kod ve ay varsa değerini değiştirir. Onaylı hakedişler etkilenmez.</summary>
public record KaydetEndekslerCommand(List<EndeksSatiri> Satirlar) : ICommand<int>;

public class KaydetEndekslerCommandValidator : AbstractValidator<KaydetEndekslerCommand>
{
    public KaydetEndekslerCommandValidator()
    {
        RuleFor(x => x.Satirlar).NotEmpty().Must(s => s.Count <= 5000).WithMessage("Bir seferde en fazla 5.000 endeks girilebilir.");
        RuleForEach(x => x.Satirlar).ChildRules(s =>
        {
            s.RuleFor(i => i.Kod).NotEmpty().MaximumLength(EndeksDegeri.KodMaxLength);
            s.RuleFor(i => i.Ay).NotEmpty().InclusiveBetween(new(2000, 1, 1), new(2100, 12, 31));
            s.RuleFor(i => i.Deger).GreaterThan(0);
        });
    }
}

public class KaydetEndekslerCommandHandler(IEndeksRepository endeksler, IUnitOfWork unitOfWork) : IRequestHandler<KaydetEndekslerCommand, int>
{
    public async Task<int> Handle(KaydetEndekslerCommand request, CancellationToken cancellationToken)
    {
        // Aynı kod ve ay iki kez geldiyse sonuncusu geçerlidir.
        var gelen = request.Satirlar.Select(s => new EndeksDegeri(s.Kod, s.Ay, s.Deger)).GroupBy(e => (e.Kod, e.Ay)).Select(g => g.Last()).ToList();
        var mevcut = (await endeksler.GetByKodlarAsync(gelen.Select(e => e.Kod).Distinct().ToList(), cancellationToken)).ToDictionary(e => (e.Kod, e.Ay));
        foreach (var e in gelen)
        {
            if (mevcut.TryGetValue((e.Kod, e.Ay), out var eski)) eski.DegerBelirle(e.Deger);
            else endeksler.Add(e);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return gelen.Count;
    }
}

public record SilEndeksCommand(Guid Id) : ICommand<Unit>;

public class SilEndeksCommandHandler(IEndeksRepository endeksler, IUnitOfWork unitOfWork) : IRequestHandler<SilEndeksCommand, Unit>
{
    public async Task<Unit> Handle(SilEndeksCommand request, CancellationToken cancellationToken)
    {
        endeksler.Delete(await endeksler.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(EndeksDegeri), request.Id));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

/// <summary>Yıl boşsa bütün yıllar; en yeni ay önce.</summary>
public record GetEndekslerQuery(int? Yil) : IRequest<List<EndeksDto>>;

public class GetEndekslerQueryHandler(IYardimciQueryRepository sorgular) : IRequestHandler<GetEndekslerQuery, List<EndeksDto>>
{
    public Task<List<EndeksDto>> Handle(GetEndekslerQuery request, CancellationToken cancellationToken) => sorgular.GetEndekslerAsync(request.Yil, cancellationToken);
}
