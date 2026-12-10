using Application.Features.Hakedisler.DTOs;
using MediatR;

namespace Application.Features.Hakedisler.Queries.GetHakedisById
{
    public record GetHakedisByIdQuery(Guid Id) : IRequest<HakedisDto>;
}
