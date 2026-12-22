using Modules.ProgressPayment.Application.Features.Taseronlar.DTOs;
using BuildingBlocks.Application.Pagination;
using MediatR;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Queries.GetTaseronlar
{
    public class GetTaseronlarQuery : PaginatedRequest, IRequest<PaginatedResponse<TaseronDto>>
    {
        /// <summary>Unvan veya vergi no içinde arar.</summary>
        public string? Arama { get; set; }
    }
}
