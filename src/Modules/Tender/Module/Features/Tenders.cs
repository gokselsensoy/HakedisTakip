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
using Modules.Projects.Contracts;
using Modules.Tender.Checks;
using Modules.Tender.Contracts;
using Modules.Tender.Domain;
using Modules.Tender.Persistence;
using Modules.Tender.Reading;
using Modules.Tender.Reports;

namespace Modules.Tender.Features;

public record TenderDocumentDto(Guid Id, bool IsOffer, string FileName, long Size, int PageCount, int ItemCount, DateTime CreatedAt);

public record TenderDto(
    Guid Id, Guid ProjectId, string ProjectName, string Name, string? RegistrationNo, DateOnly PriceDate, IReadOnlyList<NonPriceBand> Bands,
    Guid? ContractId, DateTime? SentToContractAt, List<TenderDocumentDto> Documents);

public record GetTendersQuery : IRequest<List<TenderDto>>;

internal class GetTendersQueryHandler(TenderDbContext context, IProjectDirectory projects) : IRequestHandler<GetTendersQuery, List<TenderDto>>
{
    public async Task<List<TenderDto>> Handle(GetTendersQuery request, CancellationToken cancellationToken)
    {
        var tenders = await context.Tenders.AsNoTracking().OrderByDescending(t => t.CreatedAt).ToListAsync(cancellationToken);
        // Okunan içerik megabaytlarca olabilir; listede yalnız özet bilgiler çekilir.
        var documents = (await context.Documents.AsNoTracking().OrderBy(d => d.CreatedAt)
            .Select(d => new { d.TenderId, Dto = new TenderDocumentDto(d.Id, d.IsOffer, d.FileName, d.Size, d.PageCount, d.ItemCount, d.CreatedAt) })
            .ToListAsync(cancellationToken)).ToLookup(d => d.TenderId, d => d.Dto);
        var names = new Dictionary<Guid, string>();
        foreach (var id in tenders.Select(t => t.ProjectId).Distinct())
            names[id] = (await projects.FindAsync(id, cancellationToken))?.Name ?? "(silinmiş proje)";
        return tenders.Select(t => new TenderDto(t.Id, t.ProjectId, names[t.ProjectId], t.Name, t.RegistrationNo, t.PriceDate, t.Bands,
            t.ContractId, t.SentToContractAt, documents[t.Id].ToList())).ToList();
    }
}

public record CreateTenderCommand(Guid ProjectId, string Name, string? RegistrationNo, DateOnly PriceDate) : ICommand<Guid>;

public class CreateTenderCommandValidator : AbstractValidator<CreateTenderCommand>
{
    public CreateTenderCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(TenderFile.NameMaxLength);
        RuleFor(x => x.RegistrationNo).MaximumLength(TenderFile.RegistrationNoMaxLength);
        RuleFor(x => x.PriceDate).NotEmpty();
    }
}

internal class CreateTenderCommandHandler(TenderDbContext context, IProjectDirectory projects) : IRequestHandler<CreateTenderCommand, Guid>
{
    public async Task<Guid> Handle(CreateTenderCommand r, CancellationToken cancellationToken)
    {
        if (await projects.FindAsync(r.ProjectId, cancellationToken) is null) throw new NotFoundException("Project", r.ProjectId);
        var tender = TenderFile.Create(r.ProjectId, r.Name, r.RegistrationNo, r.PriceDate);
        context.Tenders.Add(tender);
        await context.SaveChangesAsync(cancellationToken);
        return tender.Id;
    }
}

public record UpdateTenderCommand(Guid Id, string Name, string? RegistrationNo, DateOnly PriceDate, List<NonPriceBand> Bands) : ICommand;

public class UpdateTenderCommandValidator : AbstractValidator<UpdateTenderCommand>
{
    public UpdateTenderCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(TenderFile.NameMaxLength);
        RuleFor(x => x.RegistrationNo).MaximumLength(TenderFile.RegistrationNoMaxLength);
        RuleFor(x => x.PriceDate).NotEmpty();
        RuleFor(x => x.Bands).NotNull().Must(b => b.Count <= 50).WithMessage("En fazla 50 fiyat dışı unsur girilebilir.");
        RuleForEach(x => x.Bands).ChildRules(b =>
        {
            b.RuleFor(i => i.Item).NotEmpty().MaximumLength(50);
            b.RuleFor(i => i.MinPercent).InclusiveBetween(0, 100);
            b.RuleFor(i => i.MaxPercent).InclusiveBetween(0, 100).GreaterThanOrEqualTo(i => i.MinPercent).WithMessage("Azami oran asgari orandan küçük olamaz.");
            b.RuleFor(i => i.Points).InclusiveBetween(0, 100);
        });
    }
}

internal class UpdateTenderCommandHandler(TenderDbContext context) : IRequestHandler<UpdateTenderCommand>
{
    public async Task Handle(UpdateTenderCommand r, CancellationToken cancellationToken)
    {
        var tender = await context.FindTenderAsync(r.Id, cancellationToken);
        tender.Update(r.Name, r.RegistrationNo, r.PriceDate, r.Bands);
        await context.SaveChangesAsync(cancellationToken);
    }
}

public record DeleteTenderCommand(Guid Id) : ICommand;

internal class DeleteTenderCommandHandler(TenderDbContext context, IFileStorage files) : IRequestHandler<DeleteTenderCommand>
{
    public async Task Handle(DeleteTenderCommand request, CancellationToken cancellationToken)
    {
        (await context.FindTenderAsync(request.Id, cancellationToken)).EnsureOpen();
        var keys = await context.Documents.Where(d => d.TenderId == request.Id).Select(d => d.StorageKey).ToListAsync(cancellationToken);
        await context.Tenders.Where(t => t.Id == request.Id).ExecuteDeleteAsync(cancellationToken); // belgeler cascade
        foreach (var key in keys) await files.DeleteAsync(key, CancellationToken.None);
    }
}

/// <summary>Depoya yazılmış belgeyi okur ve ihaleye ekler. Yeni teklif, önceki teklifin yerine geçer.</summary>
public record AddDocumentCommand(Guid TenderId, bool IsOffer, string FileName, string StorageKey, long Size, string Sha256) : ICommand<Guid>;

public class AddDocumentCommandValidator : AbstractValidator<AddDocumentCommand>
{
    public AddDocumentCommandValidator() => RuleFor(x => x.FileName).NotEmpty().MaximumLength(TenderDocument.FileNameMaxLength);
}

internal class AddDocumentCommandHandler(TenderDbContext context, IFileStorage files) : IRequestHandler<AddDocumentCommand, Guid>
{
    public async Task<Guid> Handle(AddDocumentCommand r, CancellationToken cancellationToken)
    {
        (await context.FindTenderAsync(r.TenderId, cancellationToken)).EnsureOpen();
        var existing = await context.Documents.Where(d => d.TenderId == r.TenderId)
            .Select(d => new { d.Id, d.IsOffer, d.Sha256, d.StorageKey }).ToListAsync(cancellationToken);
        if (existing.Any(d => d.Sha256 == r.Sha256))
            throw new DomainException("Bu dosya bu ihaleye zaten yüklenmiş.", ApplicationErrorCodes.KayitZatenVar);

        DocumentContent content;
        await using (var stream = await files.OpenAsync(r.StorageKey, cancellationToken))
            content = Path.GetExtension(r.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? PdfReader.Read(stream) : ExcelScheduleReader.Read(stream, r.FileName);
        if (r.IsOffer && content.Items.Count == 0)
            throw BuildingBlocks.Infrastructure.Files.TableFile.Invalid("Dosya", "Teklif dosyasında cetvel bulunamadı. Fiyatlanmış cetveli Excel olarak yükleyin.");

        var document = TenderDocument.Create(r.TenderId, r.IsOffer, r.FileName, r.StorageKey, r.Size, r.Sha256, content);
        var replaced = existing.Where(d => r.IsOffer && d.IsOffer).ToList();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        foreach (var old in replaced) await context.Documents.Where(d => d.Id == old.Id).ExecuteDeleteAsync(cancellationToken);
        context.Documents.Add(document);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        foreach (var old in replaced) await files.DeleteAsync(old.StorageKey, CancellationToken.None);
        return document.Id;
    }
}

public record DeleteDocumentCommand(Guid Id) : ICommand;

internal class DeleteDocumentCommandHandler(TenderDbContext context, IFileStorage files) : IRequestHandler<DeleteDocumentCommand>
{
    public async Task Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await context.Documents.Where(d => d.Id == request.Id).Select(d => new { d.TenderId, d.StorageKey }).FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(TenderDocument), request.Id);
        (await context.FindTenderAsync(document.TenderId, cancellationToken)).EnsureOpen();
        await context.Documents.Where(d => d.Id == request.Id).ExecuteDeleteAsync(cancellationToken);
        await files.DeleteAsync(document.StorageKey, CancellationToken.None);
    }
}

public record GetDocumentFileQuery(Guid Id) : IRequest<(string Key, string Name)>;

internal class GetDocumentFileQueryHandler(TenderDbContext context) : IRequestHandler<GetDocumentFileQuery, (string Key, string Name)>
{
    public async Task<(string Key, string Name)> Handle(GetDocumentFileQuery request, CancellationToken cancellationToken)
    {
        var file = await context.Documents.Where(d => d.Id == request.Id).Select(d => new { d.StorageKey, d.FileName }).FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(TenderDocument), request.Id);
        return (file.StorageKey, file.FileName);
    }
}

/// <summary>Bulgular saklanmaz, her seferinde belgelerden hesaplanır; belge veya fiyat listesi değişince kendiliğinden güncellenir.</summary>
public record GetTenderReportQuery(Guid Id) : IRequest<TenderReport>;

internal class GetTenderReportQueryHandler(TenderDbContext context, ICatalogPrices catalog) : IRequestHandler<GetTenderReportQuery, TenderReport>
{
    public async Task<TenderReport> Handle(GetTenderReportQuery request, CancellationToken cancellationToken)
    {
        var tender = await context.FindTenderAsync(request.Id, cancellationToken);
        var documents = (await context.Documents.AsNoTracking().Where(d => d.TenderId == tender.Id).OrderBy(d => d.CreatedAt).ToListAsync(cancellationToken))
            .Select(d => new DocumentInput(d.Id, d.FileName, d.IsOffer, d.Content)).ToList();
        var codes = documents.Where(d => !d.IsOffer).SelectMany(d => d.Content.Items).Select(i => i.PozCode?.Replace(" ", "")).OfType<string>().Distinct().ToList();
        var prices = await catalog.FindAsync(codes, tender.PriceDate, cancellationToken);
        return TenderChecker.Check(documents, prices, tender.Bands);
    }
}

/// <param name="RevisionIds">Doluysa rapora model karşılaştırması da eklenir.</param>
public record GetTenderExcelQuery(Guid Id, IReadOnlyList<Guid> RevisionIds, decimal TolerancePercent) : IRequest<(byte[] Content, string Name)>;

internal class GetTenderExcelQueryHandler(TenderDbContext context, ISender sender) : IRequestHandler<GetTenderExcelQuery, (byte[] Content, string Name)>
{
    public async Task<(byte[] Content, string Name)> Handle(GetTenderExcelQuery request, CancellationToken cancellationToken)
    {
        var tender = await context.FindTenderAsync(request.Id, cancellationToken);
        var report = await sender.Send(new GetTenderReportQuery(request.Id), cancellationToken);
        var comparison = request.RevisionIds.Count == 0 ? null
            : await sender.Send(new CompareWithModelQuery(request.Id, request.RevisionIds, request.TolerancePercent), cancellationToken);
        return (TenderExcelReport.Create(tender, report, comparison), $"ihale-kontrol-{tender.RegistrationNo?.Replace('/', '-') ?? tender.CreatedAt.ToString("yyyyMMdd")}.xlsx");
    }
}

/// <summary>Kazanılan teklifin kalemlerini boş bir taslak sözleşmeye aktarır.</summary>
public record SendToContractCommand(Guid TenderId, Guid ContractId) : ICommand;

internal class SendToContractCommandHandler(TenderDbContext context, IContractDirectory contracts, ISender sender) : IRequestHandler<SendToContractCommand>
{
    public async Task Handle(SendToContractCommand r, CancellationToken cancellationToken)
    {
        var tender = await context.FindTenderAsync(r.TenderId, cancellationToken);
        tender.EnsureOpen();
        var contract = await contracts.FindAsync(r.ContractId, cancellationToken) ?? throw new NotFoundException("Contract", r.ContractId);
        if (contract.ProjectId != tender.ProjectId) throw Rule("Sözleşme bu ihalenin projesine ait değil.");
        if (!contract.IsEmptyDraft) throw Rule("Kalemler yalnız henüz kalemi olmayan taslak bir sözleşmeye aktarılabilir.");

        var report = await sender.Send(new GetTenderReportQuery(tender.Id), cancellationToken);
        if (report.Offer is null) throw Rule("Önce fiyatlanmış teklifi yükleyin.");
        if (report.Findings.Any(f => f is { Category: FindingCategory.Offer, Severity: Checks.Severity.Error }))
            throw Rule("Teklifte düzeltilmemiş hatalar var; kalemler aktarılamaz.");

        tender.SendToContract(contract.Id, DateTime.UtcNow);
        context.Enqueue(new TenderPricedIntegrationEvent(Guid.NewGuid(), tender.Id, contract.Id, ContractItems(report.Items)));
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Sözleşmede poz numarası benzersizdir. Cetvelin farklı bölümlerinde aynı fiyatla geçen poz tek kalemde toplanır;
    /// fiyatı veya birimi farklıysa "15.150.1006 (2)" diye ayrılır.
    /// </summary>
    internal static List<PricedItem> ContractItems(IReadOnlyList<CheckedItem> items)
    {
        var used = new Dictionary<string, int>();
        return items.Where(i => i is { OfferUnitPrice: > 0, Item.Quantity: > 0 })
            .GroupBy(i => (Code: i.Item.Label, i.Item.Unit, i.OfferUnitPrice, Table: i.Item.PozCode is null ? i.Item.Table : 0))
            .Select(g =>
            {
                var code = g.Key.Code.Length > 40 ? g.Key.Code[..40] : g.Key.Code;
                var count = used[code] = used.GetValueOrDefault(code) + 1;
                var name = g.First().Item.Name;
                return new PricedItem(count == 1 ? code : $"{code} ({count})", name.Length > 500 ? name[..500] : name, g.Key.Unit, g.Sum(i => i.Item.Quantity!.Value), g.Key.OfferUnitPrice!.Value);
            }).ToList();
    }

    private static DomainException Rule(string message) => new(message, ErrorCodes.DomainRuleViolation);
}

internal static class TenderQueries
{
    public static async Task<TenderFile> FindTenderAsync(this TenderDbContext context, Guid id, CancellationToken cancellationToken) =>
        await context.Tenders.FirstOrDefaultAsync(t => t.Id == id, cancellationToken) ?? throw new NotFoundException("Tender", id);
}
