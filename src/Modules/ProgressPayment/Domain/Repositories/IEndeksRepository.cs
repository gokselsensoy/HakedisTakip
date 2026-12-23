using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.Endeksler;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;

namespace Modules.ProgressPayment.Domain.Repositories
{
    public interface IEndeksRepository : IRepository<EndeksDegeri>
    {
        /// <summary>Verilen kodların bütün aylardaki değerleri.</summary>
        Task<List<EndeksDegeri>> GetByKodlarAsync(IReadOnlyCollection<string> kodlar, CancellationToken cancellationToken = default);
    }

    public interface IIsDegisikligiRepository : IRepository<IsDegisikligi>
    {
        Task<IsDegisikligi?> GetWithSatirlarAsync(Guid id, CancellationToken cancellationToken = default);
        Task<int> SonNoAsync(Guid sozlesmeId, CancellationToken cancellationToken = default);
        Task<bool> KaynakVarMiAsync(string kaynakRef, CancellationToken cancellationToken = default);
    }

    public interface IEkDosyaRepository : IRepository<EkDosya>
    {
        Task<int> SayAsync(Guid hakedisId, CancellationToken cancellationToken = default);
    }
}
