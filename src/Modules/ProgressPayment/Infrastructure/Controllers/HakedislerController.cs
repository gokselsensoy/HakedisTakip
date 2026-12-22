using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.AddHakedisKesintisi;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirGecikmeGunu;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirKumulatifMiktarlar;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnayaGonderHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnaylaHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.ReddetHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.RemoveHakedisKesintisi;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisById;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisler;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisRaporu;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    [ApiController]
    [Route("api/hakedisler")]
    public class HakedislerController : ControllerBase
    {
        private readonly ISender _sender;

        public HakedislerController(ISender sender) => _sender = sender;

        /// <summary>
        /// Sözleşmenin bir sonraki dönem hakedişini oluşturur. Önceki hakedişin kümülatif miktarları
        /// otomatik olarak "önceki" sütununa taşınır.
        /// </summary>
        [Authorize(Policy = Permissions.EditPayments)]
        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] CreateHakedisCommand command, CancellationToken ct)
        {
            var id = await _sender.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        /// <summary>Hakediş detayı: kalemler, kesintiler ve icmal (özet) tutarları.</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(HakedisDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
            Ok(await _sender.Send(new GetHakedisByIdQuery(id), ct));

        /// <summary>
        /// Hakediş raporunu indirir: icmal + yapılan işler listesi. format=Excel (varsayılan) veya Pdf.
        /// Onaylanmamış hakedişlerde raporun üstünde "TASLAK" uyarısı yer alır.
        /// </summary>
        [HttpGet("{id:guid}/rapor")]
        [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/pdf", "application/json")]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetRapor(Guid id, [FromQuery] RaporFormati format = RaporFormati.Excel, CancellationToken ct = default)
        {
            var dosya = await _sender.Send(new GetHakedisRaporuQuery(id, format), ct);
            return File(dosya.Icerik, dosya.IcerikTuru, dosya.DosyaAdi);
        }

        /// <summary>Bir sözleşmenin hakedişlerini listeler (en yeni dönem önce).</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PaginatedResponse<HakedisListeDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetList([FromQuery] GetHakedislerQuery query, CancellationToken ct) =>
            Ok(await _sender.Send(query, ct));

        /// <summary>Kalemlere KÜMÜLATİF miktar girer (işin başından bu dönem sonuna kadar toplam).</summary>
        [Authorize(Policy = Permissions.EnterQuantities)]
        [HttpPut("{id:guid}/miktarlar")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> GirMiktarlar(Guid id, [FromBody] GirKumulatifMiktarlarCommand command, CancellationToken ct)
        {
            await _sender.Send(command with { HakedisId = id }, ct);
            return NoContent();
        }

        /// <summary>Bu dönemde cezalandırılacak gecikme gününü girer (ceza sözleşmedeki günlük orana göre hesaplanır).</summary>
        [Authorize(Policy = Permissions.EditPayments)]
        [HttpPut("{id:guid}/gecikme-gunu")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> GirGecikmeGunu(Guid id, [FromBody] GirGecikmeGunuCommand command, CancellationToken ct)
        {
            await _sender.Send(command with { HakedisId = id }, ct);
            return NoContent();
        }

        /// <summary>Ceza, malzeme mahsubu, SGK/vergi borcu gibi elle kesinti ekler.</summary>
        [Authorize(Policy = Permissions.EditDeductions)]
        [HttpPost("{id:guid}/kesintiler")]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
        public async Task<IActionResult> AddKesinti(Guid id, [FromBody] AddHakedisKesintisiCommand command, CancellationToken ct) =>
            Ok(await _sender.Send(command with { HakedisId = id }, ct));

        [Authorize(Policy = Permissions.EditDeductions)]
        [HttpDelete("{id:guid}/kesintiler/{kesintiId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RemoveKesinti(Guid id, Guid kesintiId, CancellationToken ct)
        {
            await _sender.Send(new RemoveHakedisKesintisiCommand(id, kesintiId), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.EditPayments)]
        [HttpPost("{id:guid}/onaya-gonder")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> OnayaGonder(Guid id, CancellationToken ct)
        {
            await _sender.Send(new OnayaGonderHakedisCommand(id), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ApprovePayments)]
        [HttpPost("{id:guid}/onayla")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Onayla(Guid id, CancellationToken ct)
        {
            await _sender.Send(new OnaylaHakedisCommand(id), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ApprovePayments)]
        [HttpPost("{id:guid}/reddet")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Reddet(Guid id, [FromBody] ReddetRequest request, CancellationToken ct)
        {
            await _sender.Send(new ReddetHakedisCommand(id, request.RedNotu), ct);
            return NoContent();
        }

        public record ReddetRequest(string RedNotu);
    }
}
