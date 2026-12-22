using BuildingBlocks.Application.Tenancy;
using MediatR;
using Microsoft.Extensions.Options;
using Modules.Catalog.Domain;
using Modules.Catalog.Features;
using Modules.Identity.Features;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.AddHakedisKesintisi;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirGecikmeGunu;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirKumulatifMiktarlar;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnayaGonderHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands.OnaylaHakedis;
using Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisById;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AddSozlesmeKalemi;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AktiflestirSozlesme;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.CreateSozlesme;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Application.Features.Taseronlar.Commands.CreateTaseron;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;
using Modules.Projects.Features;

namespace WebApi.Demo
{
    /// <summary>
    /// Demo firmasının verisi. Tablolara doğrudan yazmaz, kullanıcının geçtiği komutlardan geçer; böylece demo verisi
    /// iş kurallarına her zaman uyar. Yalnız demo firmasına dokunur.
    /// </summary>
    public class DemoDataSeeder(
        ISender sender,
        ICurrentTenant currentTenant,
        DemoUsers demoUsers,
        IEnumerable<ITenantDataCleaner> cleaners,
        ILogger<DemoDataSeeder> logger)
    {
        public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            if (!services.GetRequiredService<IOptions<DemoOptions>>().Value.Enabled) return;
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().EnsureSeededAsync(cancellationToken);
        }

        /// <summary>Örnek veriyi yalnız demo firmasında hiç proje yoksa ekler; var olan veriye dokunmaz.</summary>
        public async Task EnsureSeededAsync(CancellationToken ct)
        {
            await demoUsers.EnsureCreatedAsync(ct);
            currentTenant.Use(WellKnownTenants.Demo);
            if ((await sender.Send(new GetProjectsQuery { PageSize = 1 }, ct)).TotalCount == 0)
                await SeedAsync(ct);
        }

        public async Task ResetAsync(CancellationToken ct)
        {
            await demoUsers.EnsureCreatedAsync(ct);
            currentTenant.Use(WellKnownTenants.Demo);
            foreach (var cleaner in cleaners.OrderBy(c => c.Order))
                await cleaner.ClearAsync(WellKnownTenants.Demo, ct);
            await SeedAsync(ct);
            logger.LogInformation("Demo firmasının verisi sıfırlandı.");
        }

        private async Task SeedAsync(CancellationToken ct)
        {
            var ocakFiyatlari = ReadPrices();
            var temmuzFiyatlari = ocakFiyatlari
                .Select(r => r with { UnitPrice = Math.Round(r.UnitPrice * 1.12m, 2, MidpointRounding.AwayFromZero) })
                .ToList();
            await sender.Send(new ImportUnitPriceBookCommand("Temsili fiyat listesi 2026 Ocak", new(2026, 1, 1), ocakFiyatlari), ct);
            await sender.Send(new ImportUnitPriceBookCommand("Temsili fiyat listesi 2026 Temmuz", new(2026, 7, 1), temmuzFiyatlari), ct);

            var konut = await sender.Send(new CreateProjectCommand("KONUT-01", "Göktepe Konutları", "İstanbul / Kadıköy", new(2026, 1, 5)), ct);
            var okul = await sender.Send(new CreateProjectCommand("OKUL-01", "24 Derslikli Ortaokul", "Ankara / Çankaya", new(2026, 2, 2)), ct);
            var kaba = await sender.Send(new CreateTaseronCommand("Örnek Kaba Yapı Ltd. Şti.", "1111111111", "Demo Yetkili", null, null), ct);
            var ince = await sender.Send(new CreateTaseronCommand("Örnek Yapı Taahhüt A.Ş.", "2222222222", "Demo Yetkili", null, null), ct);

            // Özel taşeron sözleşmesi: 1. hakediş onaylı, 2. hakediş taslak.
            var ozel = await Sozlesme(konut, kaba, "TS-2026-001", "Kaba inşaat işleri", new(2026, 1, 5),
                HesapProfili.Ozel(AliciTuru.BelirlenmisAlici),
                [("15.150.1006", 1200), ("15.160.1003", 140), ("15.180.1003", 6500)], ocakFiyatlari, ct);
            var ozel1 = await Hakedis(ozel, new(2026, 1, 5), new(2026, 1, 31), 0.20m, ct);
            await sender.Send(new AddHakedisKesintisiCommand
            {
                HakedisId = ozel1, Tur = HakedisKesintiTuru.MalzemeMahsubu,
                Aciklama = "Ana yükleniciden alınan bağ teli", Tutar = 18_500
            }, ct);
            await Onayla(ozel1, ct);
            await Hakedis(ozel, new(2026, 2, 1), new(2026, 2, 28), 0.45m, ct);

            // Kamu yapım işi: avans, gecikme cezası, stopaj ve damga vergisi görünür; onay bekliyor.
            var kamu = await Sozlesme(okul, ince, "KY-2026-014", "Ortaokul yapım işi", new(2026, 2, 2),
                HesapProfili.Kamu(avansTutari: 1_500_000, gunlukGecikmeCezasiOrani: 0.0006m, gecikmeCezasiTavanOrani: 0.15m),
                [("15.150.1005", 900), ("15.160.1004", 95), ("15.220.1012", 3800), ("15.275.1101", 7200)], ocakFiyatlari, ct);
            var kamu1 = await Hakedis(kamu, new(2026, 2, 2), new(2026, 2, 28), 0.30m, ct);
            await sender.Send(new GirGecikmeGunuCommand { HakedisId = kamu1, Gun = 4 }, ct);
            await sender.Send(new OnayaGonderHakedisCommand(kamu1), ct);
        }

        private async Task<Guid> Sozlesme(Guid proje, Guid taseron, string no, string konu, DateOnly tarih, HesapProfili profil,
            (string Poz, decimal Miktar)[] kalemler, IReadOnlyList<PriceRow> fiyatlar, CancellationToken ct)
        {
            var id = await sender.Send(new CreateSozlesmeCommand(proje, taseron, no, konu, tarih, profil.ToDto()), ct);
            foreach (var (poz, miktar) in kalemler)
            {
                var fiyat = fiyatlar.Single(f => f.PozCode == poz);
                await sender.Send(new AddSozlesmeKalemiCommand
                {
                    SozlesmeId = id, PozNo = poz, Tanim = fiyat.Description, Birim = fiyat.Unit,
                    Miktar = miktar, BirimFiyat = fiyat.UnitPrice
                }, ct);
            }
            await sender.Send(new AktiflestirSozlesmeCommand(id), ct);
            return id;
        }

        private async Task<Guid> Hakedis(Guid sozlesme, DateOnly baslangic, DateOnly bitis, decimal ilerleme, CancellationToken ct)
        {
            var id = await sender.Send(new CreateHakedisCommand(sozlesme, baslangic, bitis), ct);
            var hakedis = await sender.Send(new GetHakedisByIdQuery(id), ct);
            await sender.Send(new GirKumulatifMiktarlarCommand
            {
                HakedisId = id,
                Kalemler = hakedis.Kalemler
                    .Select(k => new GirKumulatifMiktarlarCommand.KalemMiktari(k.Id, Math.Round(k.SozlesmeMiktari * ilerleme, 3)))
                    .ToList()
            }, ct);
            return id;
        }

        private async Task Onayla(Guid hakedis, CancellationToken ct)
        {
            await sender.Send(new OnayaGonderHakedisCommand(hakedis), ct);
            await sender.Send(new OnaylaHakedisCommand(hakedis), ct);
        }

        private static IReadOnlyList<PriceRow> ReadPrices()
        {
            const string name = "WebApi.Demo.temsili-birim-fiyatlar.csv";
            using var stream = typeof(DemoDataSeeder).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"{name} gömülü kaynağı bulunamadı.");
            return PriceFileParser.Parse(stream, name);
        }
    }
}
