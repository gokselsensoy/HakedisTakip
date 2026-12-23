using Modules.ProgressPayment.Application.Features.Taseronlar.Commands;
using Modules.ProgressPayment.Application.Features.Taseronlar.Commands.CreateTaseron;
using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronById;
using Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronlar;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    [ApiController]
    [Route("api/taseronlar")]
    public class TaseronlarController : ControllerBase
    {
        private readonly ISender _sender;

        public TaseronlarController(ISender sender) => _sender = sender;

        /// <summary>Yeni taşeron firma kaydeder.</summary>
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] CreateTaseronCommand command, CancellationToken ct)
        {
            var id = await _sender.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Update(Guid id, [FromBody] GuncelleTaseronCommand command, CancellationToken ct)
        {
            await _sender.Send(command with { Id = id }, ct);
            return NoContent();
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TaseronDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
            Ok(await _sender.Send(new GetTaseronByIdQuery(id), ct));

        [HttpGet]
        [ProducesResponseType(typeof(PaginatedResponse<TaseronDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetList([FromQuery] GetTaseronlarQuery query, CancellationToken ct) =>
            Ok(await _sender.Send(query, ct));
    }
}
