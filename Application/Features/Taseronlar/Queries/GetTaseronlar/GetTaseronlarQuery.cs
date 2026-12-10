using Application.Features.Taseronlar.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Taseronlar.Queries.GetTaseronlar
{
    public class GetTaseronlarQuery : PaginatedRequest, IRequest<PaginatedResponse<TaseronDto>>
    {
        /// <summary>Unvan veya vergi no içinde arar.</summary>
        public string? Arama { get; set; }
    }
}
