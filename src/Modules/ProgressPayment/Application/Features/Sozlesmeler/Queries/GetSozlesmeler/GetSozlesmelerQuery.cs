using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using BuildingBlocks.Application.Pagination;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeler
{
    public class GetSozlesmelerQuery : PaginatedRequest, IRequest<PaginatedResponse<SozlesmeListeDto>>
    {
        public Guid? ProjeId { get; set; }
        public Guid? TaseronId { get; set; }
    }
}
