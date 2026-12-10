using Application.Features.Projeler.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Projeler.Queries.GetProjeler
{
    public class GetProjelerQuery : PaginatedRequest, IRequest<PaginatedResponse<ProjeDto>>
    {
        /// <summary>Kod veya ad içinde arar.</summary>
        public string? Arama { get; set; }
    }
}
