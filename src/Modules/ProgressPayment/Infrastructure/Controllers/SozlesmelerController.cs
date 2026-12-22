using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AddSozlesmeKalemi;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.CreateSozlesme;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.RemoveSozlesmeKalemi;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeById;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeler;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    [ApiController]
    [Route("api/sozlesmeler")]
    public class SozlesmelerController : ControllerBase
    {
        private readonly ISender _sender;

        public SozlesmelerController(ISender sender) => _sender = sender;

        /// <summary>Taslak durumda yeni taşeron sözleşmesi oluşturur.</summary>
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] CreateSozlesmeCommand command, CancellationToken ct)
        {
            var id = await _sender.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(SozlesmeDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
            Ok(await _sender.Send(new GetSozlesmeByIdQuery(id), ct));

        /// <summary>Sözleşmeleri listeler (proje ve/veya taşerona göre filtrelenebilir).</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PaginatedResponse<SozlesmeListeDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetList([FromQuery] GetSozlesmelerQuery query, CancellationToken ct) =>
            Ok(await _sender.Send(query, ct));

        /// <summary>Birim fiyat cetveline kalem (poz) ekler. Sadece taslak sözleşmelerde.</summary>
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost("{id:guid}/kalemler")]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
        public async Task<IActionResult> AddKalem(Guid id, [FromBody] AddSozlesmeKalemiCommand command, CancellationToken ct) =>
            Ok(await _sender.Send(command with { SozlesmeId = id }, ct));

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpDelete("{id:guid}/kalemler/{kalemId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RemoveKalem(Guid id, Guid kalemId, CancellationToken ct)
        {
            await _sender.Send(new RemoveSozlesmeKalemiCommand(id, kalemId), ct);
            return NoContent();
        }

        /// <summary>Sözleşmeyi yürürlüğe alır; kalemler kilitlenir ve hakediş yapılabilir hale gelir.</summary>
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost("{id:guid}/aktiflestir")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Aktiflestir(Guid id, CancellationToken ct)
        {
            await _sender.Send(new AktiflestirSozlesmeCommand(id), ct);
            return NoContent();
        }
    }
}
