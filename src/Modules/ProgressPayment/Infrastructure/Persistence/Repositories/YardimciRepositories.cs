using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.Endeksler;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Repositories
{
    public class EndeksRepository(ProgressPaymentDbContext context) : BaseRepository<EndeksDegeri>(context), IEndeksRepository
    {
        public Task<List<EndeksDegeri>> GetByKodlarAsync(IReadOnlyCollection<string> kodlar, CancellationToken cancellationToken = default) =>
            _context.Endeksler.Where(e => kodlar.Contains(e.Kod)).ToListAsync(cancellationToken);
    }

    public class IsDegisikligiRepository(ProgressPaymentDbContext context) : BaseRepository<IsDegisikligi>(context), IIsDegisikligiRepository
    {
        public Task<IsDegisikligi?> GetWithSatirlarAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.IsDegisiklikleri.Include(d => d.Satirlar).FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        public async Task<int> SonNoAsync(Guid sozlesmeId, CancellationToken cancellationToken = default) =>
            await _context.IsDegisiklikleri.Where(d => d.SozlesmeId == sozlesmeId).MaxAsync(d => (int?)d.No, cancellationToken) ?? 0;

        public Task<bool> KaynakVarMiAsync(string kaynakRef, CancellationToken cancellationToken = default) =>
            _context.IsDegisiklikleri.AnyAsync(d => d.KaynakRef == kaynakRef, cancellationToken);
    }

    public class EkDosyaRepository(ProgressPaymentDbContext context) : BaseRepository<EkDosya>(context), IEkDosyaRepository
    {
        public Task<int> SayAsync(Guid hakedisId, CancellationToken cancellationToken = default) =>
            _context.EkDosyalar.CountAsync(d => d.HakedisId == hakedisId, cancellationToken);
    }
}
