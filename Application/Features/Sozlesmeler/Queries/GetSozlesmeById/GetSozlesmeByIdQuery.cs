using Application.Features.Sozlesmeler.DTOs;
using MediatR;

namespace Application.Features.Sozlesmeler.Queries.GetSozlesmeById
{
    public record GetSozlesmeByIdQuery(Guid Id) : IRequest<SozlesmeDto>;
}
