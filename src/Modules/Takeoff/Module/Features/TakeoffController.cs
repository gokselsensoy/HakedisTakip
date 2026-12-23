using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Files;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Takeoff.Reports;
using System.Text;

namespace Modules.Takeoff.Features;

/// <summary>IFC modelinden metraj: model revizyonları, poz eşleme, revizyon farkı.</summary>
[ApiController]
[Route("api/takeoff")]
public class TakeoffController(ISender sender) : ControllerBase
{
    private const long MaxFileSize = 100 * 1024 * 1024;

    [HttpGet("models")]
    public Task<List<ModelDto>> GetModels([FromQuery] Guid? projectId, CancellationToken ct) => sender.Send(new GetModelsQuery(projectId), ct);

    [HttpPost("models")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<Guid> CreateModel(CreateModelCommand command, CancellationToken ct) => sender.Send(command, ct);

    [HttpDelete("models/{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> DeleteModel(Guid id, CancellationToken ct) => SendAsync(new DeleteModelCommand(id), ct);

    /// <summary>Modelin yeni revizyonunu yükler; okuma arka planda yapılır.</summary>
    [HttpPost("models/{id:guid}/revisions")]
    [Authorize(Policy = Permissions.ManageContracts)]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<Guid> Upload(Guid id, [FromForm] string label, IFormFile file,
        [FromServices] IFileStorage files, [FromServices] ICurrentTenant tenant, CancellationToken ct)
    {
        if (!await IsStepFileAsync(file, ct))
            throw TableFile.Invalid("Dosya", "Yalnız .ifc (STEP) dosyası yüklenebilir. Sıkıştırılmış .ifczip dosyasını önce açın.");

        await using var content = file.OpenReadStream();
        var stored = await files.SaveAsync(tenant.Id!.Value, content, ct);
        try
        {
            return await sender.Send(new AddRevisionCommand(id, label, Path.GetFileName(file.FileName), stored.Key, stored.Size, stored.Sha256), ct);
        }
        catch
        {
            await files.DeleteAsync(stored.Key, CancellationToken.None);
            throw;
        }
    }

    [HttpDelete("revisions/{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> DeleteRevision(Guid id, CancellationToken ct) => SendAsync(new DeleteRevisionCommand(id), ct);

    [HttpPost("revisions/{id:guid}/reprocess")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> Reprocess(Guid id, CancellationToken ct) => SendAsync(new ReprocessRevisionCommand(id), ct);

    /// <summary>Yüklenen IFC dosyası; 3B görüntüleyici de bunu açar.</summary>
    [HttpGet("revisions/{id:guid}/file")]
    public async Task<IActionResult> Download(Guid id, [FromServices] IFileStorage files, CancellationToken ct)
    {
        var (key, name) = await sender.Send(new GetRevisionFileQuery(id), ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(await files.OpenAsync(key, ct), "application/octet-stream", name);
    }

    [HttpGet("revisions/{id:guid}")]
    public Task<TakeoffDto> GetTakeoff(Guid id, [FromQuery] DateOnly? priceDate, CancellationToken ct) => sender.Send(new GetTakeoffQuery(id, priceDate), ct);

    /// <summary>Kat ve poz bazında metraj cetveli (Excel).</summary>
    [HttpGet("revisions/{id:guid}/excel")]
    public async Task<IActionResult> GetExcel(Guid id, [FromQuery] DateOnly? priceDate, CancellationToken ct)
    {
        var (content, name) = await sender.Send(new GetTakeoffExcelQuery(id, priceDate), ct);
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    /// <summary>
    /// Tasarımcıya gönderilecek BCF 2.1 dosyası: modeldeki eksik ve şüpheli elemanlar; baseId verilirse o revizyondan bu yana değişenler.
    /// </summary>
    [HttpGet("revisions/{id:guid}/bcf")]
    public async Task<IActionResult> GetBcf(Guid id, [FromQuery] Guid? baseId, [FromQuery] DateOnly? priceDate, CancellationToken ct)
    {
        var (content, name) = await sender.Send(new GetBcfQuery(id, baseId, priceDate), ct);
        return File(content, BcfFile.ContentType, name);
    }

    [HttpGet("revisions/{id:guid}/diff")]
    public Task<DiffDto> GetDiff(Guid id, [FromQuery] Guid baseId, [FromQuery] DateOnly? priceDate, CancellationToken ct) =>
        sender.Send(new GetDiffQuery(baseId, id, priceDate), ct);

    [HttpPut("matches")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> DecideMatch(DecideMatchCommand command, CancellationToken ct) => SendAsync(command, ct);

    public record ApproveRequest(Guid ContractId, Guid? BaseRevisionId, DateOnly PriceDate);

    [HttpPost("revisions/{id:guid}/approve")]
    [Authorize(Policy = Permissions.ApproveChanges)]
    public Task<IActionResult> Approve(Guid id, ApproveRequest r, CancellationToken ct) =>
        SendAsync(new ApproveRevisionCommand(id, r.ContractId, r.BaseRevisionId, r.PriceDate), ct);

    /// <summary>Onaylanan metrajdan bir pozun satırları; onaylı metraj yoksa 204.</summary>
    [HttpGet("contracts/{contractId:guid}/measurement")]
    public Task<ApprovedMeasurementDto?> GetApprovedMeasurement(Guid contractId, [FromQuery] string pozCode, CancellationToken ct) =>
        sender.Send(new GetApprovedMeasurementQuery(contractId, pozCode), ct);

    [HttpGet("mapping-rules")]
    public Task<List<MappingRuleDto>> GetRules(CancellationToken ct) => sender.Send(new GetMappingRulesQuery(), ct);

    [HttpPost("mapping-rules")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<Guid> CreateRule(CreateMappingRuleCommand command, CancellationToken ct) => sender.Send(command, ct);

    [HttpDelete("mapping-rules/{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> DeleteRule(Guid id, CancellationToken ct) => SendAsync(new DeleteMappingRuleCommand(id), ct);

    [HttpPost("mapping-rules/starter")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<int> AddStarterRules(CancellationToken ct) => sender.Send(new AddStarterRulesCommand(), ct);

    [HttpPut("type-mappings")]
    [Authorize(Policy = Permissions.ManageContracts)]
    public Task<IActionResult> SaveTypeMapping(SaveTypeMappingCommand command, CancellationToken ct) => SendAsync(command, ct);

    private async Task<IActionResult> SendAsync(IRequest command, CancellationToken ct)
    {
        await sender.Send(command, ct);
        return NoContent();
    }

    private static async Task<bool> IsStepFileAsync(IFormFile file, CancellationToken ct)
    {
        const string signature = "ISO-10303-21";
        var buffer = new byte[64]; // önünde BOM veya boşluk olabilir
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
        return Encoding.ASCII.GetString(buffer, 0, read).Contains(signature);
    }
}
