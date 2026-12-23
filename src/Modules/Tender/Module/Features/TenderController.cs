using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Files;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Takeoff.Contracts;
using Modules.Tender.Checks;

namespace Modules.Tender.Features;

/// <summary>İhale belgelerinin ve teklifin tutarlılık kontrolü.</summary>
[ApiController]
[Route("api/tenders")]
public class TenderController(ISender sender) : ControllerBase
{
    private const long MaxFileSize = 50 * 1024 * 1024;
    private const decimal DefaultTolerance = 5;

    [HttpGet]
    public Task<List<TenderDto>> GetAll(CancellationToken ct) => sender.Send(new GetTendersQuery(), ct);

    [HttpPost]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<Guid> Create(CreateTenderCommand command, CancellationToken ct) => sender.Send(command, ct);

    public record UpdateRequest(string Name, string? RegistrationNo, DateOnly PriceDate, List<NonPriceBand> Bands);

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> Update(Guid id, UpdateRequest r, CancellationToken ct) =>
        SendAsync(new UpdateTenderCommand(id, r.Name, r.RegistrationNo, r.PriceDate, r.Bands), ct);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct) => SendAsync(new DeleteTenderCommand(id), ct);

    /// <summary>İdarenin belgesini veya firmanın fiyatlanmış teklifini yükler; içerik hemen okunur.</summary>
    [HttpPost("{id:guid}/documents")]
    [Authorize(Policy = Permissions.ManageContracts)]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<Guid> Upload(Guid id, [FromForm] bool isOffer, IFormFile file,
        [FromServices] IFileStorage files, [FromServices] ICurrentTenant tenant, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        await EnsureSupportedAsync(file.FileName, content, ct);
        var stored = await files.SaveAsync(tenant.Id!.Value, content, ct);
        try
        {
            return await sender.Send(new AddDocumentCommand(id, isOffer, Path.GetFileName(file.FileName), stored.Key, stored.Size, stored.Sha256), ct);
        }
        catch
        {
            await files.DeleteAsync(stored.Key, CancellationToken.None);
            throw;
        }
    }

    [HttpDelete("documents/{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> DeleteDocument(Guid id, CancellationToken ct) => SendAsync(new DeleteDocumentCommand(id), ct);

    /// <summary>Yüklenen dosya. PDF tarayıcıda açılır; böylece bulgudaki sayfaya gidilebilir.</summary>
    [HttpGet("documents/{id:guid}/file")]
    public async Task<IActionResult> Download(Guid id, [FromServices] IFileStorage files, CancellationToken ct)
    {
        var (key, name) = await sender.Send(new GetDocumentFileQuery(id), ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        var content = await files.OpenAsync(key, ct);
        return Path.GetExtension(name).Equals(".pdf", StringComparison.OrdinalIgnoreCase)
            ? File(content, "application/pdf")
            : File(content, "application/octet-stream", name);
    }

    [HttpGet("{id:guid}/report")]
    public Task<TenderReport> GetReport(Guid id, CancellationToken ct) => sender.Send(new GetTenderReportQuery(id), ct);

    /// <summary>Cetveldeki miktarlar ile projedeki IFC modellerinden çıkan metraj, poz poz.</summary>
    [HttpGet("{id:guid}/model-comparison")]
    public Task<ModelComparison> CompareWithModel(
        Guid id, CancellationToken ct, [FromQuery] Guid[] revisionId, [FromQuery] decimal tolerance = DefaultTolerance) =>
        sender.Send(new CompareWithModelQuery(id, revisionId, tolerance), ct);

    public record LiveComparisonRequest(string Model, List<LiveElement> Elements, decimal TolerancePercent = DefaultTolerance);

    /// <summary>
    /// Cetveli tasarım programında açık olan modelle karşılaştırır (Revit eklentisi). Gönderilen elemanlar kaydedilmez.
    /// </summary>
    [HttpPost("{id:guid}/live-comparison")]
    [RequestSizeLimit(MaxFileSize)]
    public Task<LiveComparison> CompareWithLiveModel(Guid id, LiveComparisonRequest r, CancellationToken ct) =>
        sender.Send(new CompareWithLiveModelQuery(id, r.Model, r.Elements, r.TolerancePercent), ct);

    /// <summary>Revizyon verilirse rapora model karşılaştırması da eklenir.</summary>
    [HttpGet("{id:guid}/excel")]
    public async Task<IActionResult> GetExcel(
        Guid id, CancellationToken ct, [FromQuery] Guid[] revisionId, [FromQuery] decimal tolerance = DefaultTolerance)
    {
        var (content, name) = await sender.Send(new GetTenderExcelQuery(id, revisionId, tolerance), ct);
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    public record SendToContractRequest(Guid ContractId);

    [HttpPost("{id:guid}/contract")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> SendToContract(Guid id, SendToContractRequest r, CancellationToken ct) => SendAsync(new SendToContractCommand(id, r.ContractId), ct);

    private async Task<IActionResult> SendAsync(IRequest command, CancellationToken ct)
    {
        await sender.Send(command, ct);
        return NoContent();
    }

    /// <summary>Uzantıya değil dosyanın ilk baytlarına da bakılır; içerik sonra tarayıcıda PDF olarak açılacak.</summary>
    private static async Task EnsureSupportedAsync(string fileName, Stream content, CancellationToken ct)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".pdf" or ".xlsx" or ".csv")) throw TableFile.Invalid("Dosya", "Yalnız PDF, .xlsx veya .csv dosyası yüklenebilir.");
        if (extension != ".pdf") return;
        var start = new byte[5];
        await content.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false, ct);
        content.Position = 0;
        if (!start.AsSpan().SequenceEqual("%PDF-"u8)) throw TableFile.Invalid("Dosya", "Dosya geçerli bir PDF değil.");
    }
}
