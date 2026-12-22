using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisById
{
    public record GetHakedisByIdQuery(Guid Id) : IRequest<HakedisDto>;
}
