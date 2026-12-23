using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Denetim;
using Modules.ProgressPayment.Application.Features.Endeksler;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Infrastructure.Persistence.Denetim;

namespace Modules.ProgressPayment.Infrastructure.Persistence.QueryRepositories
{
    public class YardimciQueryRepository(ProgressPaymentDbContext context) : IYardimciQueryRepository
    {
        public Task<List<EndeksDto>> GetEndekslerAsync(int? yil, CancellationToken cancellationToken = default) =>
            context.Endeksler.AsNoTracking()
                .Where(e => yil == null || e.Ay.Year == yil)
                .OrderByDescending(e => e.Ay).ThenBy(e => e.Kod)
                .Select(e => new EndeksDto(e.Id, e.Kod, e.Ay, e.Deger))
                .ToListAsync(cancellationToken);

        public Task<List<IsDegisikligi>> GetIsDegisiklikleriAsync(Guid sozlesmeId, CancellationToken cancellationToken = default) =>
            context.IsDegisiklikleri.AsNoTracking().Include(d => d.Satirlar)
                .Where(d => d.SozlesmeId == sozlesmeId).OrderByDescending(d => d.No).ToListAsync(cancellationToken);

        public Task<EkDosya?> GetEkDosyaAsync(Guid hakedisId, Guid ekDosyaId, CancellationToken cancellationToken = default) =>
            context.EkDosyalar.AsNoTracking().FirstOrDefaultAsync(d => d.Id == ekDosyaId && d.HakedisId == hakedisId, cancellationToken);

        public Task<PaginatedResponse<DenetimKaydiDto>> GetDenetimKayitlariAsync(GetDenetimKayitlariQuery query, CancellationToken cancellationToken = default) =>
            context.DenetimKayitlari.AsNoTracking()
                .Where(k => query.KayitId == null || k.KayitId == query.KayitId)
                .OrderByDescending(k => k.Sira)
                .Select(k => new DenetimKaydiDto(k.Sira, k.Zaman, k.KullaniciAdi, k.Islem, k.KayitId, k.Veri, k.Hash))
                .ToPaginatedAsync(query, cancellationToken);

        public async Task<DenetimDogrulamaDto> DogrulaDenetimAsync(CancellationToken cancellationToken = default)
        {
            var beklenen = DenetimKaydi.Baslangic;
            long sira = 0;
            await foreach (var k in context.DenetimKayitlari.AsNoTracking().OrderBy(k => k.Sira).AsAsyncEnumerable().WithCancellation(cancellationToken))
            {
                sira++;
                if (k.Sira != sira || k.OncekiHash != beklenen || k.Hash != k.HashHesapla()) return new(false, sira, sira);
                beklenen = k.Hash;
            }
            return new(true, sira, null);
        }
    }
}
