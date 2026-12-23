using BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Odemeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.Projects.Contracts;

namespace Modules.ProgressPayment.Infrastructure.Persistence.QueryRepositories
{
    /// <summary>
    /// Tutarlar domain'de hesaplandığı için firmanın bütün onaylı hakedişleri kalemleriyle yüklenir.
    /// Binlerce hakedişe çıkan bir firmada onay anındaki net tutar ve teminat tabloya yazılıp oradan okunmalıdır.
    /// </summary>
    public class OdemeQueryRepository(ProgressPaymentDbContext context, IProjectDirectory projeler) : IOdemeQueryRepository
    {
        public async Task<OdemeRaporuDto> GetRaporAsync(DateOnly bugun, CancellationToken cancellationToken = default)
        {
            var hakedisler = await context.Hakedisler.AsNoTracking()
                .Include(h => h.Kalemler).Include(h => h.Kesintiler).Include(h => h.FiyatFarklari).AsSplitQuery()
                .Where(h => h.Durum == HakedisDurumu.Onaylandi).ToListAsync(cancellationToken);
            var sozlesmeIdleri = hakedisler.Select(h => h.SozlesmeId).Distinct().ToList();
            var sozlesmeler = await (
                    from s in context.Sozlesmeler.AsNoTracking()
                    join t in context.Taseronlar on s.TaseronId equals t.Id
                    where sozlesmeIdleri.Contains(s.Id)
                    select new { Sozlesme = s, t.Unvan })
                .IgnoreQueryFilters([QueryFilters.SoftDelete]).ToDictionaryAsync(x => x.Sozlesme.Id, cancellationToken);
            var takipler = await context.OdemeTakipleri.AsNoTracking().Include(t => t.Odemeler).ToDictionaryAsync(t => t.HakedisId, cancellationToken);
            var iadeler = (await context.TeminatIadeleri.AsNoTracking().ToListAsync(cancellationToken)).ToLookup(i => i.SozlesmeId);

            var projeAdlari = new Dictionary<Guid, ProjectSummary?>();
            foreach (var id in sozlesmeler.Values.Select(s => s.Sozlesme.ProjeId).Distinct())
                projeAdlari[id] = await projeler.FindAsync(id, cancellationToken);

            var satirlar = hakedisler.Select(h =>
                {
                    var (s, unvan) = (sozlesmeler[h.SozlesmeId].Sozlesme, sozlesmeler[h.SozlesmeId].Unvan);
                    return new OdemeSatiriDto(h.Id, s.Id, s.ProjeId, projeAdlari[s.ProjeId]?.Name ?? "", s.SozlesmeNo, unvan, h.DonemNo, h.Kesin,
                        OdemeOzetiDto.Olustur(h, s.OdemeKosullari, takipler.GetValueOrDefault(h.Id), bugun));
                })
                .OrderBy(s => s.Ozet.Kalan == 0).ThenBy(s => s.Ozet.SonGun ?? DateOnly.MaxValue).ThenBy(s => s.SozlesmeNo).ThenBy(s => s.DonemNo)
                .ToList();

            var teminatlar = hakedisler.GroupBy(h => h.SozlesmeId).SelectMany(g =>
            {
                var s = sozlesmeler[g.Key].Sozlesme;
                return TeminatDefteri.Hesapla(s.HesapProfili.Mod, s.OdemeKosullari, s.KabulTarihleri, g.Select(h => h.Icmal), iadeler[s.Id].Select(i => (i.Tur, i.Tutar)))
                    .Select(t => (s.ProjeId, Satir: t));
            }).ToLookup(t => t.ProjeId, t => t.Satir);

            var projeSatirlari = satirlar.GroupBy(s => s.ProjeId).Select(g => new ProjeOdemeDto(
                    g.Key, projeAdlari[g.Key]?.Code ?? "", projeAdlari[g.Key]?.Name ?? "",
                    // Eksi hakediş ödenmez; alacak olarak toplamı düşürmemesi için dışarıda bırakılır.
                    g.Sum(s => Math.Max(s.Ozet.Odenecek, 0)), g.Sum(s => s.Ozet.Odenen), g.Sum(s => s.Ozet.Kalan),
                    g.Where(s => s.Ozet.GecikmeGunu > 0).Sum(s => s.Ozet.Kalan),
                    teminatlar[g.Key].Sum(t => t.Bakiye), teminatlar[g.Key].Sum(t => t.IadeEdilebilir)))
                .OrderBy(p => p.Kod).ToList();

            return new(projeSatirlari, satirlar);
        }
    }
}
