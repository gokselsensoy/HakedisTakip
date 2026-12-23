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
