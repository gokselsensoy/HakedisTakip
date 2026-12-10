using Domain.Entities.Projeler;
using Domain.SeedWork;

namespace Domain.Repositories
{
    public interface IProjeRepository : IRepository<Proje>
    {
        Task<bool> KodVarMiAsync(string kod, CancellationToken cancellationToken = default);
    }
}
