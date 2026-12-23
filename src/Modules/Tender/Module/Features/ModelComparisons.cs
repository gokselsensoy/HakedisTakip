using BuildingBlocks.Application.Common;
using BuildingBlocks.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Modules.Takeoff.Contracts;
using Modules.Tender.Checks;
using Modules.Tender.Persistence;

namespace Modules.Tender.Features;

/// <summary>Cetveldeki miktarları aynı projedeki modellerin metrajıyla karşılaştırır. Bulgular gibi saklanmaz, her seferinde hesaplanır.</summary>
/// <param name="TolerancePercent">Bu orana kadar fark uyumlu sayılır.</param>
public record CompareWithModelQuery(Guid TenderId, IReadOnlyList<Guid> RevisionIds, decimal TolerancePercent) : IRequest<ModelComparison>;

public class CompareWithModelQueryValidator : AbstractValidator<CompareWithModelQuery>
{
    public CompareWithModelQueryValidator()
    {
        RuleFor(x => x.RevisionIds).NotEmpty().WithMessage("En az bir model revizyonu seçin.").Must(r => r.Count <= 10).WithMessage("En çok 10 model seçilebilir.");
        RuleFor(x => x.TolerancePercent).InclusiveBetween(0, 100);
    }
}

internal class CompareWithModelQueryHandler(TenderDbContext context, ISender sender, ITakeoffQuantities takeoff)
    : IRequestHandler<CompareWithModelQuery, ModelComparison>
{
    public async Task<ModelComparison> Handle(CompareWithModelQuery request, CancellationToken cancellationToken)
    {
        var tender = await context.FindTenderAsync(request.TenderId, cancellationToken);
        var models = await takeoff.GetAsync(tender.ProjectId, request.RevisionIds, tender.PriceDate, cancellationToken);
        // Aynı modelin iki revizyonu toplanırsa bina iki kez sayılır.
        if (models.GroupBy(m => m.ModelId).FirstOrDefault(g => g.Count() > 1) is { } twice)
            throw new DomainException($"'{twice.First().Model}' modelinin yalnız bir revizyonu seçilebilir.", ErrorCodes.DomainRuleViolation);
        var report = await sender.Send(new GetTenderReportQuery(tender.Id), cancellationToken);
        return ModelComparer.Compare(report.Items, models, request.TolerancePercent);
    }
}

/// <param name="Elements">Yalnız bir poza bağlanan veya sorunu olan elemanlar; eklenti satıra tıklanınca bunları seçer.</param>
public record LiveComparison(ModelComparison Comparison, IReadOnlyList<LiveElementTakeoff> Elements);

/// <summary>Cetveli, tasarım programından o anda gönderilen elemanlarla karşılaştırır. Sorgudur: model kaydı veya revizyon oluşmaz.</summary>
public record CompareWithLiveModelQuery(Guid TenderId, string Model, IReadOnlyList<LiveElement> Elements, decimal TolerancePercent)
    : IRequest<LiveComparison>;

public class CompareWithLiveModelQueryValidator : AbstractValidator<CompareWithLiveModelQuery>
{
    public const int MaxElements = 50_000;

    public CompareWithLiveModelQueryValidator()
    {
        RuleFor(x => x.Model).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TolerancePercent).InclusiveBetween(0, 100);
        RuleFor(x => x.Elements).Cascade(CascadeMode.Stop).NotEmpty().WithMessage("Modelde karşılaştırılacak eleman yok.")
            .Must(e => e.Count <= MaxElements).WithMessage($"En çok {MaxElements} eleman gönderilebilir.")
            .Must(e => e.All(x => x is { GlobalId.Length: 22, IfcClass.Length: > 0 and <= 100 })).WithMessage("Her elemanın 22 karakterlik GlobalId'si ve IFC sınıfı olmalı.")
            // Üst sınır, bozuk bir ölçünün toplamı taşırmasını önler.
            .Must(e => e.All(x => x.Quantities is null || x.Quantities.Values.All(q => q is >= 0 and < 1_000_000_000))).WithMessage("Miktarlar sıfır veya pozitif olmalı.");
    }
}

internal class CompareWithLiveModelQueryHandler(TenderDbContext context, ISender sender, ITakeoffQuantities takeoff)
    : IRequestHandler<CompareWithLiveModelQuery, LiveComparison>
{
    public async Task<LiveComparison> Handle(CompareWithLiveModelQuery request, CancellationToken cancellationToken)
    {
        var tender = await context.FindTenderAsync(request.TenderId, cancellationToken);
        var live = await takeoff.MeasureAsync(request.Model, request.Elements, tender.PriceDate, cancellationToken);
        var report = await sender.Send(new GetTenderReportQuery(tender.Id), cancellationToken);
        return new(ModelComparer.Compare(report.Items, [live.Totals], request.TolerancePercent),
            // Poz numarası karşılaştırma satırındaki yazımıyla döner; istemci metni olduğu gibi eşleştirir.
            live.Elements.Where(e => e.IsUnmapped || e.PozCodes.Count > 0 || e.Issues.Count > 0)
                .Select(e => e with { PozCodes = e.PozCodes.Select(ModelComparer.Normalize).Distinct().ToList() }).ToList());
    }
}
