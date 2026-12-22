using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Repositories
{
    public interface ITaseronRepository : IRepository<Taseron>
    {
        Task<bool> VergiNoVarMiAsync(string vergiNo, CancellationToken cancellationToken = default);
    }
}
