using Application.Features.Taseronlar.DTOs;
using MediatR;

namespace Application.Features.Taseronlar.Queries.GetTaseronById
{
    public record GetTaseronByIdQuery(Guid Id) : IRequest<TaseronDto>;
}
