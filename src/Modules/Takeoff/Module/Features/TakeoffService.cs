using BuildingBlocks.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Modules.Catalog.Contracts;
using Modules.Takeoff.Calculation;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Persistence;

namespace Modules.Takeoff.Features;

/// <summary>Bir revizyonun metrajını güncel eşleme kuralları, ölçü profili ve verilen tarihin fiyatlarıyla hesaplar.</summary>
internal class TakeoffService(TakeoffDbContext context, ICatalogPrices prices, IMeasurementRules measurement)
{
    public async Task<ModelRevision> GetRevisionAsync(Guid id, CancellationToken cancellationToken) =>
        await context.Revisions.FirstOrDefaultAsync(r => r.Id == id, cancellationToken) ?? throw new NotFoundException(nameof(ModelRevision), id);

    public async Task<(ModelRevision Revision, TakeoffResult Result, MeasurementRules Rules)> CalculateAsync(
        Guid revisionId, DateOnly priceDate, CancellationToken cancellationToken)
    {
        var revision = await GetRevisionAsync(revisionId, cancellationToken);
        revision.EnsureReady();
        var elements = await ElementsAsync(revision, cancellationToken);
        var (calculator, rules) = await CalculatorAsync(elements, priceDate, cancellationToken);
        return (revision, calculator.Calculate(elements), rules);
    }

    /// <summary>Kaydedilmemiş elemanların metrajı.</summary>
    public async Task<TakeoffResult> CalculateAsync(IReadOnlyCollection<ModelElement> elements, DateOnly priceDate, CancellationToken cancellationToken)
    {
        var (calculator, _) = await CalculatorAsync(elements, priceDate, cancellationToken);
        return calculator.Calculate(elements);
    }

    public async Task<RevisionDiff> DiffAsync(Guid baseId, Guid targetId, DateOnly priceDate, CancellationToken cancellationToken)
    {
        var (baseRevision, targetRevision) = (await GetRevisionAsync(baseId, cancellationToken), await GetRevisionAsync(targetId, cancellationToken));
        if (baseRevision.ModelId != targetRevision.ModelId || baseId == targetId)
            throw new BuildingBlocks.Domain.Exceptions.DomainException(
                "Yalnız aynı modelin iki farklı revizyonu karşılaştırılabilir.", BuildingBlocks.Application.Common.ErrorCodes.DomainRuleViolation);
        baseRevision.EnsureReady();
        targetRevision.EnsureReady();

        var (baseElements, targetElements) = (await ElementsAsync(baseRevision, cancellationToken), await ElementsAsync(targetRevision, cancellationToken));
        var decisions = await context.MatchDecisions.AsNoTracking()
            .Where(d => d.BaseRevisionId == baseId && d.TargetRevisionId == targetId).ToListAsync(cancellationToken);
        // İki revizyon aynı kural ve fiyatla hesaplanır: fark yalnız tasarımdan gelir.
        var (calculator, _) = await CalculatorAsync([.. baseElements, .. targetElements], priceDate, cancellationToken);
        return new(baseRevision, targetRevision, calculator.Calculate(baseElements), calculator.Calculate(targetElements),
            RevisionComparer.Compare(baseElements, targetElements, decisions));
    }

    private Task<List<ModelElement>> ElementsAsync(ModelRevision revision, CancellationToken cancellationToken) =>
        context.Elements.AsNoTracking().Where(e => e.RevisionId == revision.Id)
            .OrderBy(e => e.StoreyElevation).ThenBy(e => e.IfcClass).ThenBy(e => e.Name).ThenBy(e => e.GlobalId).ToListAsync(cancellationToken);

    private async Task<(TakeoffCalculator, MeasurementRules)> CalculatorAsync(
        IReadOnlyCollection<ModelElement> elements, DateOnly priceDate, CancellationToken cancellationToken)
    {
        var mapping = await context.MappingRules.AsNoTracking().ToListAsync(cancellationToken);
        var found = await prices.FindAsync(TakeoffCalculator.PozCodes(mapping, elements), priceDate, cancellationToken);
        var rules = await measurement.GetAsync(cancellationToken);
        return (new TakeoffCalculator(mapping, rules, found), rules);
    }
}

internal record RevisionDiff(ModelRevision Base, ModelRevision Target, TakeoffResult BaseTakeoff, TakeoffResult TargetTakeoff, RevisionComparison Comparison)
{
    /// <summary>Poz bazında miktar ve tutar farkları; farkı olmayan pozlar da listelenir.</summary>
    public List<PozChangeDto> PozChanges()
    {
        var (old, target) = (BaseTakeoff.Totals.ToDictionary(t => t.PozCode), TargetTakeoff.Totals.ToDictionary(t => t.PozCode));
        return old.Keys.Union(target.Keys).Order(StringComparer.Ordinal).Select(code =>
        {
            var (a, b) = (old.GetValueOrDefault(code), target.GetValueOrDefault(code));
            var any = (b ?? a)!;
            var change = (b?.Quantity ?? 0) - (a?.Quantity ?? 0);
            return new PozChangeDto(code, any.Description, any.Unit, a?.Quantity ?? 0, b?.Quantity ?? 0, change, any.UnitPrice,
                TakeoffCalculator.Amount(change, any.UnitPrice));
        }).ToList();
    }
}

public record PozChangeDto(
    string PozCode, string? Description, string Unit, decimal BaseQuantity, decimal TargetQuantity, decimal QuantityChange,
    decimal? UnitPrice, decimal? AmountChange);
