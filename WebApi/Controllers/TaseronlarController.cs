using Application.Features.Taseronlar.Commands.CreateTaseron;
using Application.Features.Taseronlar.DTOs;
using Application.Features.Taseronlar.Queries.GetTaseronById;
using Application.Features.Taseronlar.Queries.GetTaseronlar;
using Application.Shared.Pagination;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/taseronlar")]
    public class TaseronlarController : ControllerBase
    {
        private readonly ISender _sender;

        public TaseronlarController(ISender sender) => _sender = sender;

        /// <summary>Yeni taşeron firma kaydeder.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] CreateTaseronCommand command, CancellationToken ct)
        {
            var id = await _sender.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id }, id);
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
