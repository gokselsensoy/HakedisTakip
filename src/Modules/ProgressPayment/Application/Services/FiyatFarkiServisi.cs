using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Services
{
    /// <summary>
    /// Taslak hakedişin fiyat farkı satırlarını kurar: kendi dönemi + endeksi sonradan yayımlanan önceki dönemler.
    /// Miktarı değiştiren her işlemden sonra ve onaya gönderirken çağrılır.
    /// </summary>
    public class FiyatFarkiServisi(ISozlesmeRepository sozlesmeler, IHakedisRepository hakedisler, IEndeksRepository endeksler)
    {
        public async Task HesaplaAsync(Hakedis hakedis, CancellationToken cancellationToken)
        {
            if (!hakedis.FiyatFarkiVar) return;
            var sozlesme = await sozlesmeler.GetWithKalemlerAsync(hakedis.SozlesmeId, cancellationToken)
                ?? throw new InvalidOperationException("Hakedişin sözleşmesi bulunamadı.");
            var kodlar = sozlesme.FiyatFarki!.Bilesenler.Select(b => b.EndeksKodu).Distinct().ToList();
            var degerler = (await endeksler.GetByKodlarAsync(kodlar, cancellationToken)).ToDictionary(e => (e.Kod, e.Ay), e => e.Deger);
            decimal? Endeks(string kod, DateOnly ay) => degerler.TryGetValue((kod, ay), out var d) ? d : null;

            var oncekiler = (await hakedisler.GetSozlesmeHakedisleriAsync(sozlesme.Id, cancellationToken))
                .Where(h => h.DonemNo < hakedis.DonemNo).OrderBy(h => h.DonemNo).ToList();

            hakedis.FiyatFarklariniBelirle([
                .. OncekiDonemler(sozlesme, oncekiler, Endeks),
                .. BuDonem(sozlesme, hakedis, oncekiler, Endeks)]);
        }

        /// <summary>Bu hakediş dahil, farkı hiç hesaplanmamış veya geçici endeksle kalmış dönem var mı?</summary>
        public async Task<bool> KesinlesmeyenVarMiAsync(Hakedis hakedis, CancellationToken cancellationToken)
        {
            List<Hakedis> hepsi = [.. (await hakedisler.GetSozlesmeHakedisleriAsync(hakedis.SozlesmeId, cancellationToken)).Where(h => h.Id != hakedis.Id), hakedis];
            return hepsi.Any(h => h.FiyatFarkiVar && h.BuDonemIsTutari != 0 && !h.FiyatFarkiKesinlesti(hepsi));
        }

        private static FiyatFarkiSonucu Hesapla(Sozlesme s, Hakedis h, EndeksOku endeks, DateOnly? endeksAyi = null) =>
            FiyatFarkiHesaplayici.Hesapla(s.FiyatFarki!, s.IsProgrami, h.KumulatifIsTutari - h.BuDonemIsTutari, h.KumulatifIsTutari,
                h.Icmal.AvansMahsubu, h.DonemBitis, endeks, endeksAyi);

        private static IEnumerable<FiyatFarkiSatiri> BuDonem(Sozlesme s, Hakedis h, List<Hakedis> oncekiler, EndeksOku endeks)
        {
            var kesin = Hesapla(s, h, endeks);
            if (kesin.Hesaplandi) return kesin.Dilimler.Select(d => new FiyatFarkiSatiri(FiyatFarkiSatirTuru.Kesin, h.DonemNo, d));

            // md. 6/2: aynı ayda birden çok hakediş varsa önceki ayın endeksiyle geçici hesaplanır.
            var ay = FiyatFarkiHesaplayici.AyBasi(h.DonemBitis);
            if (oncekiler.All(o => FiyatFarkiHesaplayici.AyBasi(o.DonemBitis) != ay)) return [];
            return Hesapla(s, h, endeks, ay.AddMonths(-1)).Dilimler
                .Select(d => new FiyatFarkiSatiri(FiyatFarkiSatirTuru.Gecici, h.DonemNo, d));
        }

        private static IEnumerable<FiyatFarkiSatiri> OncekiDonemler(Sozlesme s, List<Hakedis> oncekiler, EndeksOku endeks)
        {
            foreach (var h in oncekiler.Where(h => h.FiyatFarkiVar && h.BuDonemIsTutari != 0))
            {
                if (h.FiyatFarkiKesinlesti(oncekiler)) continue;
                var sonuc = Hesapla(s, h, endeks);
                if (!sonuc.Hesaplandi) continue;
                foreach (var d in sonuc.Dilimler) yield return new(FiyatFarkiSatirTuru.SonradanHesaplanan, h.DonemNo, d);
                foreach (var g in h.FiyatFarklari.Where(f => f.Tur == FiyatFarkiSatirTuru.Gecici))
                    yield return new(FiyatFarkiSatirTuru.GeciciMahsubu, h.DonemNo,
                        new(g.PlanAyi, g.EndeksAyi, g.IsTutari, g.DusulenAvans, g.Pn, -g.Tutar));
            }
        }
    }
}
