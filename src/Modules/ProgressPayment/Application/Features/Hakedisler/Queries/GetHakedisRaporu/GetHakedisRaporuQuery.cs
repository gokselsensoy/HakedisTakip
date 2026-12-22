using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisRaporu
{
    public record GetHakedisRaporuQuery(Guid Id, RaporFormati Format) : IRequest<RaporDosyasi>;
}
