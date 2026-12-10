using Application.Features.Sozlesmeler.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Sozlesmeler.Queries.GetSozlesmeler
{
    public class GetSozlesmelerQuery : PaginatedRequest, IRequest<PaginatedResponse<SozlesmeListeDto>>
    {
        public Guid? ProjeId { get; set; }
        public Guid? TaseronId { get; set; }
    }
}
