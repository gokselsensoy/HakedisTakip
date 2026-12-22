using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Modules.Projects.Features;

[ApiController]
[Route("api/projects")]
public class ProjectsController(ISender sender) : ControllerBase
{
    /// <summary>Yeni proje (şantiye) oluşturur.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.ManageContracts)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateProjectCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:guid}")]
    public Task<ProjectDto> GetById(Guid id, CancellationToken ct) => sender.Send(new GetProjectByIdQuery(id), ct);

    [HttpGet]
    public Task<PaginatedResponse<ProjectDto>> GetList([FromQuery] GetProjectsQuery query, CancellationToken ct) => sender.Send(query, ct);
}
