using BuildingBlocks.Application.Services;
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
using Modules.ProgressPayment.Application.Features.Kapanis;
using Modules.ProgressPayment.Application.Features.Odemeler;
using Modules.ProgressPayment.Application.Features.Taseronlar.Commands;
using Modules.ProgressPayment.Application.Features.Taseronlar.Commands.CreateTaseron;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;
using Modules.Projects.Features;
using Modules.ProgressPayment.Application.Features.Endeksler;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands;
using Modules.ProgressPayment.Application.Features.IsDegisiklikleri;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Queries.GetSozlesmeById;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.Takeoff.Features;
using Modules.Tender.Checks;
using Modules.Tender.Features;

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
        IFileStorage files,
        DemoChain chain,
        ILogger<DemoDataSeeder> logger)
    {
        public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            var options = services.GetRequiredService<IOptions<DemoOptions>>().Value;
            if (!options.Enabled) return;
            await using var scope = services.CreateAsyncScope();
            var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
            await (options.ResetOnStartup ? seeder.ResetAsync(cancellationToken) : seeder.EnsureSeededAsync(cancellationToken));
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

            await sender.Send(new GuncelleTaseronCommand(kaba, "Örnek Kaba Yapı Ltd. Şti.", "Demo Yetkili", null, null,
                "Örnek Vergi Dairesi", "Örnek Sok. No: 5", "Ümraniye", "İstanbul"), ct);
            await sender.Send(new GuncelleTaseronCommand(ince, "Örnek Yapı Taahhüt A.Ş.", "Demo Yetkili", null, null,
                "Örnek Vergi Dairesi", "Örnek Bulvarı No: 12", "Çankaya", "Ankara"), ct);

            await sender.Send(new AddStarterRulesCommand(), ct);
            await chain.SeedAsync(ince, ct);

            // Özel taşeron sözleşmesi: 1. hakediş onaylı, 2. hakediş taslak.
            var ozel = await Sozlesme(konut, kaba, "TS-2026-001", "Kaba inşaat işleri", new(2026, 1, 5),
                HesapProfili.Ozel(AliciTuru.BelirlenmisAlici),
                [("15.150.1006", 1200), ("15.160.1003", 140), ("15.180.1003", 6500)], ocakFiyatlari, null, ct);
            var ozel1 = await Hakedis(ozel, new(2026, 1, 5), new(2026, 1, 31), 0.20m, ct);
            await sender.Send(new AddHakedisKesintisiCommand
            {
                HakedisId = ozel1, Tur = HakedisKesintiTuru.MalzemeMahsubu,
                Aciklama = "Ana yükleniciden alınan bağ teli", Tutar = 18_500
            }, ct);
            await Onayla(ozel1, ct);
            // Ücret bordrosu bilerek eksik: ödeme kaydı kilitli görünür.
            var bugun = TurkiyeSaati.Bugun;
            await sender.Send(new KaydetOdemeBelgeleriCommand(ozel1, "ORN2026000000001", bugun, null, [new(OdemeBelgesi.SgkBildirgesi, bugun)]), ct);
            var ozel2 = await Hakedis(ozel, new(2026, 2, 1), new(2026, 2, 28), 0.45m, ct);
            await MetrajEkle(ozel2, ct);

            // İşi bitmiş sözleşme: geçici kabulü yapılmış, kısmen ödenmiş; ziyaretçi kesin hakediş açıp teminat iade edebilir.
            var biten = await Sozlesme(konut, ince, "TS-2026-002", "Çevre duvarı", new(2026, 1, 12), HesapProfili.Ozel(AliciTuru.BelirlenmisAlici),
                [("15.150.1006", 60), ("15.180.1003", 420)], ocakFiyatlari, null, ct);
            var biten1 = await Hakedis(biten, new(2026, 1, 12), new(2026, 3, 31), 1m, ct);
            await Onayla(biten1, ct);
            await sender.Send(new KaydetOdemeBelgeleriCommand(biten1, "ORN2026000000002", bugun, null,
                [new(OdemeBelgesi.SgkBildirgesi, bugun), new(OdemeBelgesi.UcretBordrosu, bugun)]), ct);
            await sender.Send(new EkleOdemeCommand(biten1, bugun, 100_000, "İlk taksit"), ct);
            await sender.Send(new BelirleKabulTarihleriCommand(biten, new(new(2026, 4, 15), null, null, null)), ct);

            // Projede olmayan istinat duvarı için iş artışı; onay bekleyen taslak.
            await sender.Send(new CreateIsDegisikligiCommand(ozel, new(2026, 2, 20), "Kuzey cephe istinat duvarı projeye eklendi",
                [new("15.150.1006", null, null, 85, null), new("15.160.1003", null, null, 7.5m, null)]), ct);

            // Kamu yapım işi: avans, gecikme cezası, stopaj, damga vergisi, fiyat farkı; dört aşamalı onayın ikincisinde bekliyor.
            await sender.Send(new KaydetEndekslerCommand(TemsiliEndeksler()), ct);
            var kamu = await Sozlesme(okul, ince, "KY-2026-014", "Ortaokul yapım işi", new(2026, 2, 2),
                HesapProfili.Kamu(avansTutari: 1_500_000, gunlukGecikmeCezasiOrani: 0.0006m, gecikmeCezasiTavanOrani: 0.15m),
                [("15.150.1005", 900), ("15.160.1004", 95), ("15.220.1012", 3800), ("15.275.1101", 7200)], ocakFiyatlari, FiyatFarkiliAyarlar, ct);
            var kamu1 = await Hakedis(kamu, new(2026, 2, 2), new(2026, 2, 28), 0.30m, ct);
            await sender.Send(new GirGecikmeGunuCommand { HakedisId = kamu1, Gun = 4 }, ct);
            await sender.Send(new OnayaGonderHakedisCommand(kamu1), ct);
            await sender.Send(new OnaylaHakedisCommand(kamu1), ct);

            await ModelEkle(konut, ct);
            await IhaleEkle(okul, ct);
            await MiktarKontroluEkle(konut, ct);
        }

        /// <summary>İki revizyonlu örnek bina. Revizyon farkını ve onayı ziyaretçi kendisi dener; dosyaları arka plan servisi okur.</summary>
        private async Task ModelEkle(Guid proje, CancellationToken ct)
        {
            var model = await sender.Send(new CreateModelCommand(proje, "Statik ve mimari model"), ct);
            foreach (var rev in new[] { "A", "B" })
            {
                await using var ifc = typeof(DemoDataSeeder).Assembly.GetManifestResourceStream($"bina_rev{rev}.ifc")!;
                var dosya = await files.SaveAsync(WellKnownTenants.Demo, ifc, ct);
                await sender.Send(new AddRevisionCommand(model, $"Rev {rev}", $"bina_rev{rev}.ifc", dosya.Key, dosya.Size, dosya.Sha256), ct);
            }
        }

        /// <summary>İçine bilerek hata konmuş hayali ihale (datasets/ihale) ve hatalı teklif.</summary>
        private async Task IhaleEkle(Guid proje, CancellationToken ct)
        {
            var priceDate = new DateOnly(2026, 1, 15);
            var ihale = await sender.Send(new CreateTenderCommand(proje, "Örnek Mahalle Kreşi yapım işi", null, priceDate), ct);
            await sender.Send(new UpdateTenderCommand(ihale, "Örnek Mahalle Kreşi yapım işi", null, priceDate,
                [new NonPriceBand("15.150.1006", 15, 20, 3), new NonPriceBand("15.180.1003", 10, 15, 2)]), ct);
            foreach (var (dosyaAdi, teklif) in new[] { ("teklif-cetveli.pdf", false), ("ihale-dokumani.pdf", false), ("teklif-hatali.xlsx", true) })
            {
                await using var icerik = typeof(DemoDataSeeder).Assembly.GetManifestResourceStream($"ihale/{dosyaAdi}")!;
                var dosya = await files.SaveAsync(WellKnownTenants.Demo, icerik, ct);
                await sender.Send(new AddDocumentCommand(ihale, teklif, dosyaAdi, dosya.Key, dosya.Size, dosya.Sha256), ct);
            }
        }

        /// <summary>Konut modeliyle karşılaştırılacak cetvel: kalıbı eksik, demiri fazla yazılmış, tuğla duvarı unutulmuş.</summary>
        private async Task MiktarKontroluEkle(Guid proje, CancellationToken ct)
        {
            var ihale = await sender.Send(new CreateTenderCommand(proje, "Konut bloğu kaba inşaatı (miktar kontrolü)", null, new(2026, 1, 15)), ct);
            await using var icerik = typeof(DemoDataSeeder).Assembly.GetManifestResourceStream("ihale/konut-cetveli.csv")!;
            var dosya = await files.SaveAsync(WellKnownTenants.Demo, icerik, ct);
            await sender.Send(new AddDocumentCommand(ihale, false, "konut-cetveli.csv", dosya.Key, dosya.Size, dosya.Sha256), ct);
        }

        /// <summary>Endeks değerleri gerçek TÜİK verisi değildir; kodları da bunu söyler.</summary>
        private static List<EndeksSatiri> TemsiliEndeksler()
        {
            (string Kod, decimal Ilk, decimal AylikArtis)[] endeksler =
                [("TEMSILI-TUFE", 3500, 1.022m), ("TEMSILI-CIMENTO", 5200, 1.018m), ("TEMSILI-CELIK", 4100, 1.027m), ("TEMSILI-YIUFE", 4600, 1.02m)];
            return endeksler.SelectMany(e => Enumerable.Range(0, 2).Select(ay =>
                new EndeksSatiri(e.Kod, new DateOnly(2026, 1, 1).AddMonths(ay), Math.Round(ay == 0 ? e.Ilk : e.Ilk * e.AylikArtis, 2)))).ToList();
        }

        private async Task FiyatFarkiliAyarlar(Guid sozlesme, CancellationToken ct)
        {
            await sender.Send(new BelirleFiyatFarkiCommand(sozlesme, new FiyatFarkiAyariDto(new(2026, 1, 1), 0.90m,
            [
                new(GirdiGrubu.Iscilik, "TEMSILI-TUFE", 0.30m), new(GirdiGrubu.Mineral, "TEMSILI-CIMENTO", 0.30m),
                new(GirdiGrubu.DemirCelik, "TEMSILI-CELIK", 0.20m), new(GirdiGrubu.DigerMalzeme, "TEMSILI-YIUFE", 0.20m)
            ])), ct);
            var bedel = (await sender.Send(new GetSozlesmeByIdQuery(sozlesme), ct)).SozlesmeBedeli;
            await sender.Send(new BelirleIsProgramiCommand(sozlesme, Enumerable.Range(0, 5)
                .Select(ay => new IsProgramiAyiDto(new DateOnly(2026, 2, 1).AddMonths(ay), Math.Round(bedel / 5, 2))).ToList()), ct);
            await sender.Send(new BelirleOnayAsamalariCommand(sozlesme, Enum.GetValues<OnayAsamasi>().ToList()), ct);
        }

        /// <summary>İlk kalemin bu dönem miktarını metraj cetveliyle girer.</summary>
        private async Task MetrajEkle(Guid hakedis, CancellationToken ct)
        {
            var beton = (await sender.Send(new GetHakedisByIdQuery(hakedis), ct)).Kalemler.Single(k => k.PozNo == "15.150.1006");
            MetrajGirdisi Satir(string aciklama, decimal adet, decimal en, decimal boy, decimal yukseklik, bool minha = false) =>
                new(aciklama, adet, en, boy, yukseklik, minha, MetrajKaynagi.Elle, null);
            await sender.Send(new KaydetMetrajCommand(hakedis, beton.Id,
            [
                Satir("1. kat döşemesi", 1, 24, 36, 0.15m), Satir("1. kat kolonları", 32, 0.5m, 0.6m, 2.85m),
                Satir("1. kat perdeleri", 6, 0.3m, 5.2m, 2.85m), Satir("Merdiven boşluğu", 1, 3.2m, 5.4m, 0.15m, minha: true)
            ]), ct);
        }

        private async Task<Guid> Sozlesme(Guid proje, Guid taseron, string no, string konu, DateOnly tarih, HesapProfili profil,
            (string Poz, decimal Miktar)[] kalemler, IReadOnlyList<PriceRow> fiyatlar,
            Func<Guid, CancellationToken, Task>? ayarla, CancellationToken ct)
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
            if (ayarla is not null) await ayarla(id, ct);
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
