using Application.Features.Projeler.DTOs;
using MediatR;

namespace Application.Features.Projeler.Queries.GetProjeById
{
    public record GetProjeByIdQuery(Guid Id) : IRequest<ProjeDto>;
}
