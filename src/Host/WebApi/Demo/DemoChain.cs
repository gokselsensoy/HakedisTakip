using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirKumulatifMiktarlar;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnayaGonderHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnaylaHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisById;
using Modules.ProgressPayment.Application.Features.IsDegisiklikleri;
using Modules.ProgressPayment.Application.Features.Odemeler;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.CreateSozlesme;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeById;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;
using Modules.Projects.Features;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Features;
using Modules.Takeoff.Persistence;
using Modules.Takeoff.Processing;
using Modules.Tender.Features;
using Modules.Tender.Persistence;

namespace WebApi.Demo
{
    /// <summary>
    /// Demonun baştan sona tamamlanmış örneği: ihale → sözleşme → model → iş değişikliği → iki hakediş → ödeme.
    /// Modüller arası geçişler gerçek olaylarla (outbox) olur; sırayı beklememek için burada işletilir.
    /// Her adım ayrı bir istek gibi kendi scope'unda çalışır.
    /// </summary>
    public class DemoChain(IServiceScopeFactory scopes, RevisionProcessor revisions)
    {
        /// <summary>Arayüzdeki tur (web/src/pages/TurPage.tsx) projeyi bu kodla bulur.</summary>
        public const string ProjectCode = "KRES-01";

        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);
        private static readonly DateOnly PriceDate = new(2026, 1, 15);
        private static readonly string[] ModeldenGelenPozlar = ["15.150.1006", "15.180.1003"];

        public async Task SeedAsync(Guid taseron, CancellationToken ct)
        {
            var proje = await Send(new CreateProjectCommand(ProjectCode, "Örnek Mahalle Kreşi", "İzmir / Bornova", new(2026, 2, 2)), ct);

            // 1. İhale: belgeler ve hatasız teklif → taslak sözleşme
            var ihale = await Send(new CreateTenderCommand(proje, "Örnek Mahalle Kreşi yapım işi (kazanıldı)", null, PriceDate), ct);
            foreach (var (dosya, teklif) in new[] { ("teklif-cetveli.pdf", false), ("ihale-dokumani.pdf", false), ("teklif-dogru.xlsx", true) })
            {
                var kayit = await Save($"ihale/{dosya}", ct);
                await Send(new AddDocumentCommand(ihale, teklif, dosya, kayit.Key, kayit.Size, kayit.Sha256), ct);
            }
            var sozlesme = await Send(new CreateSozlesmeCommand(proje, taseron, "KR-2026-001", "Kreş inşaatı", new(2026, 2, 2),
                HesapProfili.Ozel(AliciTuru.BelirlenmisAlici).ToDto()), ct);
            await Send(new SendToContractCommand(ihale, sozlesme), ct);
            await ProcessOutboxUntil<TenderDbContext>(async () => (await Send(new GetSozlesmeByIdQuery(sozlesme), ct)).Kalemler.Count > 0, ct);
            await Send(new AktiflestirSozlesmeCommand(sozlesme), ct);

            // 2. Model: Rev A'nın metrajı sözleşmeye bağlanır
            var model = await Send(new CreateModelCommand(proje, "Kreş statik ve mimari modeli"), ct);
            var (revA, revB) = (await AddRevision(model, "A", ct), await AddRevision(model, "B", ct));
            await ProcessModelsUntilRead(model, ct);
            await Send(new ApproveRevisionCommand(revA, sozlesme, null, PriceDate), ct);

            // 3. Birinci hakediş: temel ve zemin katın betonu ile kalıbı modelden; onaylı ve ödenmiş
            var ilk = await Hakedis(sozlesme, new(2026, 2, 2), new(2026, 2, 28), 0.15m, ["Temel", "Zemin Kat"], ct);
            await Send(new OnayaGonderHakedisCommand(ilk), ct);
            await Send(new OnaylaHakedisCommand(ilk), ct);
            var bugun = TurkiyeSaati.Bugun;
            await Send(new KaydetOdemeBelgeleriCommand(ilk, "ORN2026000000003", bugun, null,
                [new(OdemeBelgesi.SgkBildirgesi, bugun), new(OdemeBelgesi.UcretBordrosu, bugun)]), ct);
            await Send(new EkleOdemeCommand(ilk, bugun, (await Send(new GetHakedisByIdQuery(ilk), ct)).Icmal.NetOdenecekTutar, "1. hakediş ödemesi"), ct);

            // 4. Tasarım değişti: Rev A → Rev B farkı iş değişikliği olur
            var fark = await Send(new GetDiffQuery(revA, revB, PriceDate), ct);
            foreach (var aday in fark.Candidates) // yeniden çizilmiş kiriş aynı elemandır
                await Send(new DecideMatchCommand(revA, revB, aday.Base.GlobalId, aday.Target.GlobalId, true), ct);
            await Send(new ApproveRevisionCommand(revB, sozlesme, revA, PriceDate), ct);
            await ProcessOutboxUntil<TakeoffDbContext>(async () => (await Send(new GetIsDegisiklikleriQuery(sozlesme), ct)).Count > 0, ct);
            await Send(new OnaylaIsDegisikligiCommand((await Send(new GetIsDegisiklikleriQuery(sozlesme), ct)).Single().Id), ct);

            // 5. İkinci hakediş: 1. kat ve zeminde büyüyen kolonun farkı; proje müdürünün onayını bekler
            var ikinci = await Hakedis(sozlesme, new(2026, 3, 1), new(2026, 3, 31), 0.35m, ["Temel", "Zemin Kat", "1. Kat"], ct);
            await Send(new OnayaGonderHakedisCommand(ikinci), ct);
        }

        /// <param name="demir">Donatının kümülatif gerçekleşmesi; kazı ve grobeton ilk dönemde biter, ince işler başlamamıştır.</param>
        private async Task<Guid> Hakedis(Guid sozlesme, DateOnly baslangic, DateOnly bitis, decimal demir, string[] katlar, CancellationToken ct)
        {
            var id = await Send(new CreateHakedisCommand(sozlesme, baslangic, bitis), ct);
            var hakedis = await Send(new GetHakedisByIdQuery(id), ct);
            var oranlar = new Dictionary<string, decimal> { ["15.120.1101"] = 1, ["15.150.1003"] = 1, ["15.160.1003"] = demir };
            await Send(new GirKumulatifMiktarlarCommand
            {
                HakedisId = id,
                Kalemler = hakedis.Kalemler.Where(k => oranlar.ContainsKey(k.PozNo))
                    .Select(k => new GirKumulatifMiktarlarCommand.KalemMiktari(k.Id, Math.Round(k.SozlesmeMiktari * oranlar[k.PozNo], 3))).ToList()
            }, ct);

            foreach (var poz in ModeldenGelenPozlar)
            {
                var onayli = (await Send(new GetApprovedMeasurementQuery(sozlesme, poz), ct))!;
                var odenen = hakedis.OncekiModelMetraji.Where(o => o.PozNo == poz).ToDictionary(o => o.GlobalId, o => o.Miktar);
                var satirlar = onayli.Lines.Where(l => katlar.Contains(l.Storey))
                    .Select(l => (Satir: l, Kalan: Math.Round(l.Quantity - odenen.GetValueOrDefault(l.GlobalId), 3))).Where(x => x.Kalan > 0)
                    .Select(x => new MetrajGirdisi($"{x.Satir.Storey} — {x.Satir.Element}", 1, null, x.Kalan, null, false, MetrajKaynagi.Ifc, x.Satir.GlobalId))
                    .ToList();
                await Send(new KaydetMetrajCommand(id, hakedis.Kalemler.Single(k => k.PozNo == poz).Id, satirlar), ct);
            }
            return id;
        }

        private async Task<Guid> AddRevision(Guid model, string rev, CancellationToken ct)
        {
            var dosya = await Save($"bina_rev{rev}.ifc", ct);
            return await Send(new AddRevisionCommand(model, $"Rev {rev}", $"kres_rev{rev}.ifc", dosya.Key, dosya.Size, dosya.Sha256), ct);
        }

        private async Task ProcessModelsUntilRead(Guid model, CancellationToken ct) =>
            await Until(async () =>
            {
                await revisions.ProcessNextAsync(ct);
                var durumlar = (await Send(new GetModelsQuery(null), ct)).Single(m => m.Id == model).Revisions;
                if (durumlar.FirstOrDefault(r => r.Status == RevisionStatus.Failed) is { } hatali)
                    throw new InvalidOperationException($"Demo modeli okunamadı: {hatali.Error}");
                return durumlar.All(r => r.Status == RevisionStatus.Ready);
            }, ct);

        /// <summary>Gece sıfırlamasında zamanlanmış iş de aynı mesajı alabilir; bu yüzden sonuç beklenir.</summary>
        private Task ProcessOutboxUntil<TContext>(Func<Task<bool>> bitti, CancellationToken ct) where TContext : ModuleDbContext =>
            Until(async () =>
            {
                await using var scope = NewScope();
                await scope.ServiceProvider.GetRequiredService<OutboxProcessor<TContext>>().ProcessAsync(ct);
                return await bitti();
            }, ct);

        private static async Task Until(Func<Task<bool>> adim, CancellationToken ct)
        {
            var son = DateTime.UtcNow + Timeout;
            while (!await adim())
            {
                if (DateTime.UtcNow > son) throw new TimeoutException("Demo zincirinin bir adımı zamanında tamamlanmadı.");
                await Task.Delay(200, ct);
            }
        }

        private async Task<StoredFile> Save(string kaynak, CancellationToken ct)
        {
            await using var scope = NewScope();
            await using var icerik = typeof(DemoChain).Assembly.GetManifestResourceStream(kaynak)!;
            return await scope.ServiceProvider.GetRequiredService<IFileStorage>().SaveAsync(WellKnownTenants.Demo, icerik, ct);
        }

        private async Task<T> Send<T>(IRequest<T> istek, CancellationToken ct)
        {
            await using var scope = NewScope();
            return await scope.ServiceProvider.GetRequiredService<ISender>().Send(istek, ct);
        }

        private async Task Send(IRequest istek, CancellationToken ct)
        {
            await using var scope = NewScope();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(istek, ct);
        }

        private AsyncServiceScope NewScope()
        {
            var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Use(WellKnownTenants.Demo);
            return scope;
        }
    }
}
