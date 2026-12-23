using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.ProgressPayment.Application.Features.Denetim;
using Modules.ProgressPayment.Application.Features.Endeksler;
using Modules.ProgressPayment.Infrastructure.Files;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    [ApiController]
    [Route("api/endeksler")]
    public class EndekslerController(ISender sender) : ControllerBase
    {
        [HttpGet]
        public Task<List<EndeksDto>> Listele([FromQuery] int? yil, CancellationToken ct) => sender.Send(new GetEndekslerQuery(yil), ct);

        /// <summary>Değerleri ekler veya aynı kod ve ay için günceller.</summary>
        [Authorize(Policy = Permissions.EditPayments)]
        [HttpPut]
        public Task<int> Kaydet([FromBody] List<EndeksSatiri> satirlar, CancellationToken ct) => sender.Send(new KaydetEndekslerCommand(satirlar), ct);

        /// <summary>.xlsx veya .csv: Endeks Kodu, Ay, Değer.</summary>
        [Authorize(Policy = Permissions.EditPayments)]
        [HttpPost("dosya")]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<int> Yukle(IFormFile file, CancellationToken ct) =>
            await sender.Send(new KaydetEndekslerCommand(EndeksDosyasi.Oku(await file.BellegeAl(ct), file.FileName)), ct);

        [Authorize(Policy = Permissions.EditPayments)]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Sil(Guid id, CancellationToken ct)
        {
            await sender.Send(new SilEndeksCommand(id), ct);
            return NoContent();
        }
    }

    [ApiController]
    [Route("api/denetim")]
    [Authorize(Policy = Permissions.ViewAudit)]
    public class DenetimController(ISender sender) : ControllerBase
    {
        [HttpGet]
        public Task<PaginatedResponse<DenetimKaydiDto>> Listele([FromQuery] GetDenetimKayitlariQuery query, CancellationToken ct) => sender.Send(query, ct);

        /// <summary>Hash zincirini baştan hesaplayıp kayıtların değiştirilmediğini doğrular.</summary>
        [HttpGet("dogrula")]
        public Task<DenetimDogrulamaDto> Dogrula(CancellationToken ct) => sender.Send(new DogrulaDenetimZinciriQuery(), ct);
    }
}
