using Application.Features.Taseronlar.DTOs;
using Domain.Entities.Taseronlar;
using System.Linq.Expressions;

namespace Application.Features.Taseronlar.Mappings
{
    public static class TaseronMappings
    {
        public static readonly Expression<Func<Taseron, TaseronDto>> Projeksiyon = t =>
            new TaseronDto(t.Id, t.Unvan, t.VergiNo, t.YetkiliKisi, t.Telefon, t.Eposta);
    }
}
