using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Projects.Contracts;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Persistence;
using Modules.Takeoff.Processing;

namespace Modules.Takeoff.Features;

public record ModelDto(Guid Id, Guid ProjectId, string ProjectName, string Name, List<RevisionDto> Revisions);

public record RevisionDto(
    Guid Id, int Number, string Label, string FileName, long Size, string Sha256, DateTime CreatedAt, RevisionStatus Status, string? Error,
    string? IfcSchema, int ElementCount, GeometryStatus GeometryStatus, string? GeometryError, ReadinessReport? Readiness, ApprovalDto? Approval)
{
    internal static RevisionDto From(ModelRevision r) => new(
        r.Id, r.Number, r.Label, r.FileName, r.Size, r.Sha256, r.CreatedAt, r.Status, r.Error, r.IfcSchema, r.ElementCount,
        r.GeometryStatus, r.GeometryError, r.Readiness,
        r.Approval is { } a ? new(a.ContractId, a.BaseRevisionId, a.PriceDate, a.ApprovedAt) : null);
}

public record ApprovalDto(Guid ContractId, Guid? BaseRevisionId, DateOnly PriceDate, DateTime ApprovedAt);

public record GetModelsQuery(Guid? ProjectId) : IRequest<List<ModelDto>>;

internal class GetModelsQueryHandler(TakeoffDbContext context, IProjectDirectory projects) : IRequestHandler<GetModelsQuery, List<ModelDto>>
{
    public async Task<List<ModelDto>> Handle(GetModelsQuery request, CancellationToken cancellationToken)
    {
        var models = await context.Models.AsNoTracking()
            .Where(m => request.ProjectId == null || m.ProjectId == request.ProjectId).OrderBy(m => m.Name).ToListAsync(cancellationToken);
        var ids = models.Select(m => m.Id).ToList();
        var revisions = (await context.Revisions.AsNoTracking().Where(r => ids.Contains(r.ModelId)).ToListAsync(cancellationToken)).ToLookup(r => r.ModelId);
        var names = new Dictionary<Guid, string>();
        foreach (var id in models.Select(m => m.ProjectId).Distinct())
            names[id] = (await projects.FindAsync(id, cancellationToken))?.Name ?? "(silinmiş proje)";
        return models.Select(m => new ModelDto(m.Id, m.ProjectId, names[m.ProjectId], m.Name,
            revisions[m.Id].OrderByDescending(r => r.Number).Select(RevisionDto.From).ToList())).ToList();
    }
}

public record CreateModelCommand(Guid ProjectId, string Name) : ICommand<Guid>;

public class CreateModelCommandValidator : AbstractValidator<CreateModelCommand>
{
    public CreateModelCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(IfcModel.NameMaxLength);
    }
}

internal class CreateModelCommandHandler(TakeoffDbContext context, IProjectDirectory projects) : IRequestHandler<CreateModelCommand, Guid>
{
    public async Task<Guid> Handle(CreateModelCommand request, CancellationToken cancellationToken)
    {
        if (await projects.FindAsync(request.ProjectId, cancellationToken) is null) throw new NotFoundException("Project", request.ProjectId);
        var model = IfcModel.Create(request.ProjectId, request.Name);
        if (await context.Models.AnyAsync(m => m.ProjectId == model.ProjectId && m.Name == model.Name, cancellationToken))
            throw new DomainException($"Bu projede '{model.Name}' adlı model zaten var.", ApplicationErrorCodes.KayitZatenVar);
        context.Models.Add(model);
        await context.SaveChangesAsync(cancellationToken);
        return model.Id;
    }
}

public record DeleteModelCommand(Guid Id) : ICommand;

internal class DeleteModelCommandHandler(TakeoffDbContext context, IFileStorage files) : IRequestHandler<DeleteModelCommand>
{
    public async Task Handle(DeleteModelCommand request, CancellationToken cancellationToken)
    {
        if (!await context.Models.AnyAsync(m => m.Id == request.Id, cancellationToken)) throw new NotFoundException(nameof(IfcModel), request.Id);
        var revisions = await context.Revisions.AsNoTracking().Where(r => r.ModelId == request.Id).ToListAsync(cancellationToken);
        revisions.ForEach(r => r.EnsureNotApproved());
        await context.Models.Where(m => m.Id == request.Id).ExecuteDeleteAsync(cancellationToken); // revizyonlar cascade
        foreach (var revision in revisions) await files.DeleteAsync(revision.StorageKey, CancellationToken.None);
    }
}

/// <summary>Depoya yazılmış dosyayı modelin yeni revizyonu yapar ve okunmak üzere sıraya alır.</summary>
public record AddRevisionCommand(Guid ModelId, string Label, string FileName, string StorageKey, long Size, string Sha256) : ICommand<Guid>;

public class AddRevisionCommandValidator : AbstractValidator<AddRevisionCommand>
{
    public AddRevisionCommandValidator()
    {
        RuleFor(x => x.Label).NotEmpty().MaximumLength(ModelRevision.LabelMaxLength);
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(ModelRevision.FileNameMaxLength);
    }
}

internal class AddRevisionCommandHandler(TakeoffDbContext context, RevisionQueueSignal signal) : IRequestHandler<AddRevisionCommand, Guid>
{
    public async Task<Guid> Handle(AddRevisionCommand r, CancellationToken cancellationToken)
    {
        if (!await context.Models.AnyAsync(m => m.Id == r.ModelId, cancellationToken)) throw new NotFoundException(nameof(IfcModel), r.ModelId);
        var existing = await context.Revisions.Where(x => x.ModelId == r.ModelId)
            .Select(x => new { x.Number, x.Label, x.Sha256 }).ToListAsync(cancellationToken);
        if (existing.FirstOrDefault(x => x.Sha256 == r.Sha256) is { } same)
            throw new DomainException($"Bu dosya {same.Label} olarak zaten yüklenmiş.", ApplicationErrorCodes.KayitZatenVar);
        if (existing.Any(x => string.Equals(x.Label, r.Label.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"{r.Label.Trim()} adlı revizyon zaten var.", ApplicationErrorCodes.KayitZatenVar);

        var revision = ModelRevision.Create(r.ModelId, existing.Select(x => x.Number).DefaultIfEmpty().Max() + 1, r.Label, r.FileName, r.StorageKey, r.Size, r.Sha256);
        context.Revisions.Add(revision);
        await context.SaveChangesAsync(cancellationToken);
        signal.Notify();
        return revision.Id;
    }
}

public record DeleteRevisionCommand(Guid Id) : ICommand;

internal class DeleteRevisionCommandHandler(TakeoffDbContext context, TakeoffService takeoff, IFileStorage files) : IRequestHandler<DeleteRevisionCommand>
{
    public async Task Handle(DeleteRevisionCommand request, CancellationToken cancellationToken)
    {
        var revision = await takeoff.GetRevisionAsync(request.Id, cancellationToken);
        revision.EnsureNotApproved();
        await context.Revisions.Where(r => r.Id == revision.Id).ExecuteDeleteAsync(cancellationToken);
        await files.DeleteAsync(revision.StorageKey, CancellationToken.None);
    }
}

public record ReprocessRevisionCommand(Guid Id) : ICommand;

internal class ReprocessRevisionCommandHandler(TakeoffDbContext context, TakeoffService takeoff, RevisionQueueSignal signal)
    : IRequestHandler<ReprocessRevisionCommand>
{
    public async Task Handle(ReprocessRevisionCommand request, CancellationToken cancellationToken)
    {
        var revision = await takeoff.GetRevisionAsync(request.Id, cancellationToken);
        if (revision.Status is RevisionStatus.Queued or RevisionStatus.Reading) return; // zaten sırada
        revision.Requeue();
        await context.SaveChangesAsync(cancellationToken);
        signal.Notify();
    }
}

public record GetRevisionFileQuery(Guid Id) : IRequest<(string StorageKey, string FileName)>;

internal class GetRevisionFileQueryHandler(TakeoffService takeoff) : IRequestHandler<GetRevisionFileQuery, (string, string)>
{
    public async Task<(string, string)> Handle(GetRevisionFileQuery request, CancellationToken cancellationToken)
    {
        var revision = await takeoff.GetRevisionAsync(request.Id, cancellationToken);
        return (revision.StorageKey, revision.FileName);
    }
}
