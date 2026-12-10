using Application.Features.Hakedisler.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Hakedisler.Queries.GetHakedisler
{
    public class GetHakedislerQuery : PaginatedRequest, IRequest<PaginatedResponse<HakedisListeDto>>
    {
        public Guid SozlesmeId { get; set; }
    }
}
