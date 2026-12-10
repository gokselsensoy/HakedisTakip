using Application.Features.Hakedisler.DTOs;
using MediatR;

namespace Application.Features.Hakedisler.Queries.GetHakedisRaporu
{
    public record GetHakedisRaporuQuery(Guid Id, RaporFormati Format) : IRequest<RaporDosyasi>;
}
