using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Projects.Domain;
using Modules.Projects.Persistence;

namespace Modules.Projects.Features;

public record ProjectDto(Guid Id, string Code, string Name, string? Location, DateOnly? StartDate);

public record CreateProjectCommand(string Code, string Name, string? Location, DateOnly? StartDate) : ICommand<Guid>;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(Project.CodeMaxLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Project.NameMaxLength);
        RuleFor(x => x.Location).MaximumLength(Project.LocationMaxLength);
    }
}

internal class CreateProjectCommandHandler(ProjectsDbContext context) : IRequestHandler<CreateProjectCommand, Guid>
{
    public async Task<Guid> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = Project.Create(request.Code, request.Name, request.Location, request.StartDate);
        if (await context.Projects.AnyAsync(p => p.Code == project.Code, cancellationToken))
            throw new DomainException($"'{project.Code}' kodlu proje zaten var.", ApplicationErrorCodes.KayitZatenVar);

        context.Projects.Add(project);
        await context.SaveChangesAsync(cancellationToken);
        return project.Id;
    }
}

public record GetProjectByIdQuery(Guid Id) : IRequest<ProjectDto>;

internal class GetProjectByIdQueryHandler(ProjectsDbContext context) : IRequestHandler<GetProjectByIdQuery, ProjectDto>
{
    public async Task<ProjectDto> Handle(GetProjectByIdQuery request, CancellationToken cancellationToken) =>
        await context.Projects.AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(p => new ProjectDto(p.Id, p.Code, p.Name, p.Location, p.StartDate))
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException(nameof(Project), request.Id);
}

public class GetProjectsQuery : PaginatedRequest, IRequest<PaginatedResponse<ProjectDto>>
{
    /// <summary>Kod veya ad içinde arar.</summary>
    public string? Search { get; set; }
}

internal class GetProjectsQueryHandler(ProjectsDbContext context)
    : IRequestHandler<GetProjectsQuery, PaginatedResponse<ProjectDto>>
{
    public Task<PaginatedResponse<ProjectDto>> Handle(GetProjectsQuery request, CancellationToken cancellationToken)
    {
        var query = context.Projects.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = $"%{request.Search.Trim()}%";
            query = query.Where(p => EF.Functions.ILike(p.Code, pattern) || EF.Functions.ILike(p.Name, pattern));
        }

        return query.OrderBy(p => p.Code)
            .Select(p => new ProjectDto(p.Id, p.Code, p.Name, p.Location, p.StartDate))
            .ToPaginatedAsync(request, cancellationToken);
    }
}
