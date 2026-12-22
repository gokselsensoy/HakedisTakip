using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronById
{
    public record GetTaseronByIdQuery(Guid Id) : IRequest<TaseronDto>;
}
