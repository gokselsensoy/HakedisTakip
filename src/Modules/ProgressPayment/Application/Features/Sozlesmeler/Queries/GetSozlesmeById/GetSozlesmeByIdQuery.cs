using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeById
{
    public record GetSozlesmeByIdQuery(Guid Id) : IRequest<SozlesmeDto>;
}
