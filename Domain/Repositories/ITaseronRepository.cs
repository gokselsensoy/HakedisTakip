using Domain.Entities.Taseronlar;
using Domain.SeedWork;

namespace Domain.Repositories
{
    public interface ITaseronRepository : IRepository<Taseron>
    {
        Task<bool> VergiNoVarMiAsync(string vergiNo, CancellationToken cancellationToken = default);
    }
}
