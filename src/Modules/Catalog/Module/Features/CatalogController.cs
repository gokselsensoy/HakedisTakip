using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Catalog.Contracts;

namespace Modules.Catalog.Features;

[ApiController]
[Route("api/catalog")]
public class CatalogController(ISender sender) : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    /// <summary>Verilen tarihte geçerli birim fiyatlarda arar.</summary>
    [HttpGet("prices")]
    public Task<PaginatedResponse<UnitPriceDto>> Search([FromQuery] SearchUnitPricesQuery query, CancellationToken ct) => sender.Send(query, ct);

    [HttpGet("books")]
    public Task<List<UnitPriceBookDto>> GetBooks(CancellationToken ct) => sender.Send(new GetUnitPriceBooksQuery(), ct);

    /// <summary>Tarihli birim fiyat listesini .xlsx veya .csv dosyasından alır (Poz No, Tanım, Birim, Birim Fiyat).</summary>
    [HttpPost("books")]
    [Authorize(Policy = Permissions.ManageContracts)]
    [RequestSizeLimit(MaxFileSize)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    public async Task<Guid> Import([FromForm] string name, [FromForm] DateOnly validFrom, IFormFile file, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        buffer.Position = 0;
        return await sender.Send(new ImportUnitPriceBookCommand(name, validFrom, PriceFileParser.Parse(buffer, file.FileName)), ct);
    }

    /// <summary>Modelden metraj çıkarırken uygulanan ölçü kuralları.</summary>
    [HttpGet("measurement-rules")]
    public Task<MeasurementRules> GetMeasurementRules(CancellationToken ct) => sender.Send(new GetMeasurementRulesQuery(), ct);

    [HttpPut("measurement-rules")]
    [Authorize(Policy = Permissions.ManageContracts)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SaveMeasurementRules(MeasurementRules rules, CancellationToken ct)
    {
        await sender.Send(new SaveMeasurementRulesCommand(rules), ct);
        return NoContent();
    }

    [HttpDelete("books/{id:guid}")]
    [Authorize(Policy = Permissions.ManageContracts)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteUnitPriceBookCommand(id), ct);
        return NoContent();
    }
}
