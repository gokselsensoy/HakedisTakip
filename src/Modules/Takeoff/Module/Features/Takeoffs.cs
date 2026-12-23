using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Catalog.Contracts;
using Modules.ProgressPayment.Contracts;
using Modules.Takeoff.Calculation;
using Modules.Takeoff.Contracts;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Persistence;
using Modules.Takeoff.Reports;

namespace Modules.Takeoff.Features;

public record ElementDto(
    string GlobalId, string IfcClass, string? PredefinedType, string? Name, string TypeName, string? Storey, string? Materials, string? ConcreteClass,
    MappingLayer Layer, IReadOnlyList<TakeoffLine> Lines, IReadOnlyList<TakeoffIssue> Issues)
{
    internal static ElementDto From(ElementTakeoff t) => new(
        t.Element.GlobalId, t.Element.IfcClass, t.Element.PredefinedType, t.Element.Name, t.Element.TypeName, t.Element.Storey, t.Element.Materials,
        t.Element.ConcreteClass, t.Layer, t.Lines, t.Issues);
}

/// <summary>Hiçbir poza bağlanmamış elemanlar, tip bazında: metrajdaki olası eksik kalemler.</summary>
public record UnmappedTypeDto(string IfcClass, string TypeName, int Count);

public record TakeoffDto(
    RevisionDto Revision, DateOnly PriceDate, MeasurementRules MeasurementRules, IReadOnlyList<PozTotal> Totals, decimal TotalAmount,
    List<ElementDto> Elements, List<UnmappedTypeDto> Unmapped);

/// <param name="PriceDate">Hangi tarihin birim fiyatları; boşsa bugün.</param>
public record GetTakeoffQuery(Guid RevisionId, DateOnly? PriceDate) : IRequest<TakeoffDto>;

internal class GetTakeoffQueryHandler(TakeoffService takeoff) : IRequestHandler<GetTakeoffQuery, TakeoffDto>
{
    public async Task<TakeoffDto> Handle(GetTakeoffQuery request, CancellationToken cancellationToken)
    {
        var date = request.PriceDate ?? Today;
        var (revision, result, rules) = await takeoff.CalculateAsync(request.RevisionId, date, cancellationToken);
        return new(RevisionDto.From(revision), date, rules, result.Totals, result.TotalAmount, result.Elements.Select(ElementDto.From).ToList(),
            Unmapped(result));
    }

    internal static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3)); // Türkiye saati

    internal static List<UnmappedTypeDto> Unmapped(TakeoffResult result) =>
        result.Elements.Where(e => e.Layer == MappingLayer.None)
            .GroupBy(e => (e.Element.IfcClass, e.Element.TypeName))
            .Select(g => new UnmappedTypeDto(g.Key.IfcClass, g.Key.TypeName, g.Count()))
            .OrderByDescending(u => u.Count).ThenBy(u => u.IfcClass).ToList();
}

public record GetTakeoffExcelQuery(Guid RevisionId, DateOnly? PriceDate) : IRequest<(byte[] Content, string FileName)>;

internal class GetTakeoffExcelQueryHandler(TakeoffService takeoff, TakeoffDbContext context) : IRequestHandler<GetTakeoffExcelQuery, (byte[], string)>
{
    public async Task<(byte[], string)> Handle(GetTakeoffExcelQuery request, CancellationToken cancellationToken)
    {
        var date = request.PriceDate ?? GetTakeoffQueryHandler.Today;
        var (revision, result, rules) = await takeoff.CalculateAsync(request.RevisionId, date, cancellationToken);
        var model = await context.Models.AsNoTracking().FirstAsync(m => m.Id == revision.ModelId, cancellationToken);
        return (TakeoffExcelReport.Create(model.Name, revision, date, rules, result), $"Metraj_{model.Name}_{revision.Label}.xlsx");
    }
}

// ---------------------------------------------------------------- Revizyon farkı

public record DiffElementDto(string GlobalId, string? Name, string TypeName, string IfcClass, string? Storey);

public record ElementChangeDto(
    ChangeKind Kind, DiffElementDto? Base, DiffElementDto? Target, IReadOnlyList<string> Differences, bool MatchedByUser, decimal AmountChange);

public record MatchCandidateDto(DiffElementDto Base, DiffElementDto Target, double Overlap);

public record MatchDecisionDto(string BaseGlobalId, string TargetGlobalId, bool IsSame);

public record DiffDto(
    RevisionDto Base, RevisionDto Target, DateOnly PriceDate, List<PozChangeDto> Pozs, decimal TotalAmountChange,
    List<ElementChangeDto> Changes, int UnchangedCount, List<MatchCandidateDto> Candidates, List<MatchDecisionDto> Decisions);

public record GetDiffQuery(Guid BaseId, Guid TargetId, DateOnly? PriceDate) : IRequest<DiffDto>;

internal class GetDiffQueryHandler(TakeoffService takeoff, TakeoffDbContext context) : IRequestHandler<GetDiffQuery, DiffDto>
{
    public async Task<DiffDto> Handle(GetDiffQuery request, CancellationToken cancellationToken)
    {
        var date = request.PriceDate ?? GetTakeoffQueryHandler.Today;
        var diff = await takeoff.DiffAsync(request.BaseId, request.TargetId, date, cancellationToken);
        var pozs = diff.PozChanges();
        var prices = pozs.ToDictionary(p => p.PozCode, p => p.UnitPrice ?? 0);
        var (old, target) = (Amounts(diff.BaseTakeoff), Amounts(diff.TargetTakeoff));

        var changes = diff.Comparison.Changes.Where(c => c.Kind != ChangeKind.Unchanged)
            .Select(c => new ElementChangeDto(c.Kind, Element(c.Base), Element(c.Target), c.Differences, c.MatchedByUser,
                (c.Target is { } t ? target[t.GlobalId] : 0) - (c.Base is { } b ? old[b.GlobalId] : 0)))
            .OrderBy(c => c.Kind).ThenByDescending(c => Math.Abs(c.AmountChange)).ToList();
        var decisions = await context.MatchDecisions.AsNoTracking()
            .Where(d => d.BaseRevisionId == request.BaseId && d.TargetRevisionId == request.TargetId)
            .Select(d => new MatchDecisionDto(d.BaseGlobalId, d.TargetGlobalId, d.IsSame)).ToListAsync(cancellationToken);

        return new(RevisionDto.From(diff.Base), RevisionDto.From(diff.Target), date, pozs, pozs.Sum(p => p.AmountChange ?? 0), changes,
            diff.Comparison.Changes.Count(c => c.Kind == ChangeKind.Unchanged),
            diff.Comparison.Candidates.Select(c => new MatchCandidateDto(Element(c.Base)!, Element(c.Target)!, c.Overlap)).ToList(), decisions);

        Dictionary<string, decimal> Amounts(TakeoffResult result) => result.Elements.ToDictionary(e => e.Element.GlobalId,
            e => e.Lines.Sum(l => TakeoffCalculator.Amount(l.Quantity, prices[l.PozCode]) ?? 0));
    }

    private static DiffElementDto? Element(ModelElement? e) => e is null ? null : new(e.GlobalId, e.Name, e.TypeName, e.IfcClass, e.Storey);
}

/// <param name="IsSame">Null: karar geri alınır, çift yeniden önerilir.</param>
public record DecideMatchCommand(Guid BaseId, Guid TargetId, string BaseGlobalId, string TargetGlobalId, bool? IsSame) : ICommand;

internal class DecideMatchCommandHandler(TakeoffDbContext context, TakeoffService takeoff) : IRequestHandler<DecideMatchCommand>
{
    public async Task Handle(DecideMatchCommand r, CancellationToken cancellationToken)
    {
        var target = await takeoff.GetRevisionAsync(r.TargetId, cancellationToken);
        target.EnsureNotApproved(); // onaylanan metrajın dayandığı karşılaştırma değişmesin
        await takeoff.GetRevisionAsync(r.BaseId, cancellationToken);
        if (!await context.Elements.AnyAsync(e => e.RevisionId == r.BaseId && e.GlobalId == r.BaseGlobalId, cancellationToken) ||
            !await context.Elements.AnyAsync(e => e.RevisionId == r.TargetId && e.GlobalId == r.TargetGlobalId, cancellationToken))
            throw new NotFoundException(nameof(ModelElement), r.TargetGlobalId);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var pair = context.MatchDecisions.Where(d => d.BaseRevisionId == r.BaseId && d.TargetRevisionId == r.TargetId);
        // Bir eleman en çok bir elemanla aynı sayılabilir; ters yönde eski karar varsa kalkar.
        await pair.Where(d => (d.BaseGlobalId == r.BaseGlobalId && d.TargetGlobalId == r.TargetGlobalId) ||
                              (r.IsSame == true && d.IsSame && (d.BaseGlobalId == r.BaseGlobalId || d.TargetGlobalId == r.TargetGlobalId)))
            .ExecuteDeleteAsync(cancellationToken);
        if (r.IsSame is { } same)
            context.MatchDecisions.Add(MatchDecision.Create(r.BaseId, r.TargetId, r.BaseGlobalId, r.TargetGlobalId, same));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

// ---------------------------------------------------------------- Onay ve hakediş köprüsü

/// <summary>
/// Metrajı dondurur ve sözleşmeye bağlar. Karşılaştırılan revizyon verilirse poz farkları iş değişikliği taslağı olur
/// (hakediş modülü olayı dinler).
/// </summary>
public record ApproveRevisionCommand(Guid RevisionId, Guid ContractId, Guid? BaseRevisionId, DateOnly PriceDate) : ICommand;

public class ApproveRevisionCommandValidator : AbstractValidator<ApproveRevisionCommand>
{
    public ApproveRevisionCommandValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.PriceDate).NotEmpty();
    }
}

internal class ApproveRevisionCommandHandler(
    TakeoffDbContext context, TakeoffService takeoff, IContractDirectory contracts, ICurrentUserService currentUser) : IRequestHandler<ApproveRevisionCommand>
{
    public async Task Handle(ApproveRevisionCommand r, CancellationToken cancellationToken)
    {
        var contract = await contracts.FindAsync(r.ContractId, cancellationToken) ?? throw new NotFoundException("Sozlesme", r.ContractId);
        var revision = await takeoff.GetRevisionAsync(r.RevisionId, cancellationToken);
        var model = await context.Models.FirstAsync(m => m.Id == revision.ModelId, cancellationToken);
        if (contract.ProjectId != model.ProjectId)
            throw new DomainException("Sözleşme ile model aynı projeye ait değil.", ErrorCodes.DomainRuleViolation);
        if (!contract.IsActive)
            throw new DomainException("Metraj yalnız aktif sözleşme için onaylanabilir.", ErrorCodes.DomainRuleViolation);

        TakeoffResult result;
        List<PozQuantityChange> changes = [];
        var description = $"{model.Name} {revision.Label}";
        if (r.BaseRevisionId is { } baseId)
        {
            var diff = await takeoff.DiffAsync(baseId, revision.Id, r.PriceDate, cancellationToken);
            result = diff.TargetTakeoff;
            changes = diff.PozChanges().Where(p => p.QuantityChange != 0)
                .Select(p => new PozQuantityChange(p.PozCode, p.Description ?? p.PozCode, p.Unit, p.QuantityChange, p.UnitPrice)).ToList();
            description = $"{model.Name}: {diff.Base.Label} → {revision.Label}";
        }
        else result = (await takeoff.CalculateAsync(revision.Id, r.PriceDate, cancellationToken)).Result;

        if (result.Totals.Count == 0)
            throw new DomainException("Hiçbir eleman poza bağlanmamış; onaylanacak metraj yok.", ErrorCodes.DomainRuleViolation);

        var lines = result.Elements.SelectMany(e => e.Lines.Select(l =>
            new ApprovedLine(l.PozCode, l.Unit, e.Element.GlobalId, e.Element.DisplayName, e.Element.Storey, l.Quantity))).ToList();
        revision.Approve(new(contract.Id, r.BaseRevisionId, r.PriceDate, DateTime.UtcNow,
            currentUser.UserId == Guid.Empty ? null : currentUser.UserId, lines));
        context.Enqueue(new TakeoffRevisionApprovedIntegrationEvent(
            Guid.NewGuid(), revision.Id, contract.Id, GetTakeoffQueryHandler.Today, description, changes));
        await context.SaveChangesAsync(cancellationToken);
    }
}

public record ApprovedMeasurementDto(string Revision, List<ApprovedLine> Lines);

/// <summary>Sözleşme için en son onaylanan metrajın bir poza ait satırları; hakedişin metraj cetveline aktarılır.</summary>
public record GetApprovedMeasurementQuery(Guid ContractId, string PozCode) : IRequest<ApprovedMeasurementDto?>;

internal class GetApprovedMeasurementQueryHandler(TakeoffDbContext context) : IRequestHandler<GetApprovedMeasurementQuery, ApprovedMeasurementDto?>
{
    public async Task<ApprovedMeasurementDto?> Handle(GetApprovedMeasurementQuery request, CancellationToken cancellationToken)
    {
        var approved = await context.Revisions
            .FromSql($"""SELECT * FROM takeoff."ModelRevisions" WHERE "Approval" ->> 'contractId' = {request.ContractId.ToString()}""")
            .AsNoTracking().Join(context.Models, r => r.ModelId, m => m.Id, (r, m) => new { Revision = r, m.Name }).ToListAsync(cancellationToken);
        // Aynı sözleşmeye birden çok model (statik, mimari) bağlanabilir: her modelin son onayı alınır.
        var latest = approved.GroupBy(a => a.Revision.ModelId).Select(g => g.MaxBy(a => a.Revision.Approval!.ApprovedAt)!).OrderBy(a => a.Name).ToList();
        return latest.Count == 0 ? null : new(
            string.Join(", ", latest.Select(a => $"{a.Name} {a.Revision.Label}")),
            latest.SelectMany(a => a.Revision.Approval!.Lines)
                .Where(l => string.Equals(l.PozCode, request.PozCode, StringComparison.OrdinalIgnoreCase) && l.Quantity > 0).ToList());
    }
}
