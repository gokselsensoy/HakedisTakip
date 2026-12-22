using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using BuildingBlocks.Application.Pagination;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisler
{
    public class GetHakedislerQuery : PaginatedRequest, IRequest<PaginatedResponse<HakedisListeDto>>
    {
        public Guid SozlesmeId { get; set; }
    }
}
