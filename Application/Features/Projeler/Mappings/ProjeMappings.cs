using Application.Features.Projeler.DTOs;
using Domain.Entities.Projeler;
using System.Linq.Expressions;

namespace Application.Features.Projeler.Mappings
{
    public static class ProjeMappings
    {
        /// <summary>EF Core sorgularında Select() içinde kullanılır; SQL'e çevrilir.</summary>
        public static readonly Expression<Func<Proje, ProjeDto>> Projeksiyon = p =>
            new ProjeDto(p.Id, p.Kod, p.Ad, p.Konum, p.BaslangicTarihi);

        public static ProjeDto ToDto(this Proje p) => new(p.Id, p.Kod, p.Ad, p.Konum, p.BaslangicTarihi);
    }
}
