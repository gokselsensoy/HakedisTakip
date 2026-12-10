using Application.Features.Projeler.Commands.CreateProje;
using Application.Features.Projeler.DTOs;
using Application.Features.Projeler.Queries.GetProjeById;
using Application.Features.Projeler.Queries.GetProjeler;
using Application.Shared.Pagination;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/projeler")]
    public class ProjelerController : ControllerBase
    {
        private readonly ISender _sender;

        public ProjelerController(ISender sender) => _sender = sender;

        /// <summary>Yeni proje (şantiye) oluşturur.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] CreateProjeCommand command, CancellationToken ct)
        {
            var id = await _sender.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id }, id);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ProjeDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
            Ok(await _sender.Send(new GetProjeByIdQuery(id), ct));

        [HttpGet]
        [ProducesResponseType(typeof(PaginatedResponse<ProjeDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetList([FromQuery] GetProjelerQuery query, CancellationToken ct) =>
            Ok(await _sender.Send(query, ct));
    }
}
