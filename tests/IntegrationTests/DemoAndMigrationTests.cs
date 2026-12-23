using BuildingBlocks.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Modules.Catalog.Persistence;
using Modules.Identity.Persistence;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Modules.Projects.Persistence;
using Modules.Takeoff.Persistence;
using Modules.Tender.Persistence;
using System.Text.Json;
using WebApi.Demo;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class DemoAndMigrationTests(PlatformFixture platform)
{
    [Fact]
    public async Task Demo_sifirlama_degisiklikleri_geri_alir_baska_firmaya_dokunmaz()
    {
        var other = await platform.RegisterCompanyAsync("Gerçek Firma");
        await other.CreateScenarioAsync();
        var demo = await platform.LoginDemoAsync(Roles.Admin);
        await demo.CreateScenarioAsync(); // ziyaretçinin eklediği kayıtlar

        await using (var scope = platform.App.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().ResetAsync(CancellationToken.None);

        Assert.Equal(3, (await demo.GetAsync("/api/projects")).GetProperty("totalCount").GetInt32());
        Assert.Equal(4, (await demo.GetAsync("/api/sozlesmeler")).GetProperty("totalCount").GetInt32());
        Assert.Equal(30, (await demo.GetAsync("/api/catalog/prices?date=2026-03-01")).GetProperty("totalCount").GetInt32());
        Assert.All((await demo.GetAsync("/api/takeoff/models")).EnumerateArray(), m => Assert.Equal(2, m.GetProperty("revisions").GetArrayLength()));
        Assert.Equal(1, (await other.GetAsync("/api/sozlesmeler")).GetProperty("totalCount").GetInt32());
    }

    /// <summary>Faz 7'nin bitti tanımı: ziyaretçi ihaleden ödemeye bütün zinciri tek projede bulur. Adımlar turun kullandığı uçlardan okunur.</summary>
    [Fact]
    public async Task Demo_zinciri_ihaleden_odemeye_tamamdir()
    {
        var demo = await platform.LoginDemoAsync(Roles.ProjectManager);
        var proje = (await demo.GetAsync($"/api/projects?search={DemoChain.ProjectCode}")).GetProperty("items")[0].GetProperty("id").GetGuid();
        JsonElement Tek(JsonElement liste) => liste.EnumerateArray().Single(x => x.GetProperty("projectId").GetGuid() == proje);

        var ihale = Tek(await demo.GetAsync("/api/tenders"));
        var sozlesmeId = ihale.GetProperty("contractId").GetGuid();
        var teklif = (await demo.GetAsync($"/api/tenders/{ihale.GetProperty("id").GetGuid()}/report")).GetProperty("offer").GetProperty("calculatedTotal").GetDecimal();
        var sozlesme = await demo.GetAsync($"/api/sozlesmeler/{sozlesmeId}");
        Assert.Equal(teklif, sozlesme.GetProperty("ilkSozlesmeBedeli").GetDecimal());

        var revizyonlar = Tek(await demo.GetAsync("/api/takeoff/models")).GetProperty("revisions").EnumerateArray().ToList();
        Assert.All(revizyonlar, r => Assert.Equal(sozlesmeId, r.GetProperty("approval").GetProperty("contractId").GetGuid()));

        var degisiklik = Assert.Single((await demo.GetAsync($"/api/sozlesmeler/{sozlesmeId}/is-degisiklikleri")).EnumerateArray());
        Assert.StartsWith("takeoff:", degisiklik.GetProperty("kaynakRef").GetString());
        Assert.Equal("Onaylandi", degisiklik.GetProperty("durum").GetString());
        Assert.Equal(teklif + degisiklik.GetProperty("netTutar").GetDecimal(), sozlesme.GetProperty("sozlesmeBedeli").GetDecimal());

        var hakedisler = (await demo.GetAsync($"/api/hakedisler?sozlesmeId={sozlesmeId}")).GetProperty("items").EnumerateArray().OrderBy(h => h.GetProperty("donemNo").GetInt32()).ToList();
        Assert.Equal(["Onaylandi", "Onayda"], hakedisler.Select(h => h.GetProperty("durum").GetString()));
        var (ilk, ikinci) = (await demo.GetAsync($"/api/hakedisler/{hakedisler[0].GetProperty("id")}"), await demo.GetAsync($"/api/hakedisler/{hakedisler[1].GetProperty("id")}"));
        Assert.Equal("Odendi", (await demo.GetAsync($"/api/hakedisler/{ilk.GetProperty("id")}/odeme")).GetProperty("ozet").GetProperty("durum").GetString());

        // Zeminde büyüyen S-Z-6 kolonu: ilk hakedişte 40×40 ödendi, ikincide yalnız farkı (1,026 − 0,456 m³) gelir.
        decimal Beton(JsonElement h, string eleman)
        {
            var kalem = h.GetProperty("kalemler").EnumerateArray().Single(k => k.GetProperty("pozNo").GetString() == "15.150.1006").GetProperty("id").GetGuid();
            return h.GetProperty("metrajSatirlari").EnumerateArray()
                .Where(m => m.GetProperty("hakedisKalemiId").GetGuid() == kalem && m.GetProperty("aciklama").GetString()!.EndsWith(eleman)).Sum(m => m.GetProperty("miktar").GetDecimal());
        }
        Assert.Equal((0.456m, 0.570m), (Beton(ilk, "S-Z-6"), Beton(ikinci, "S-Z-6")));
        Assert.True((await demo.GetAsync("/api/denetim/dogrula")).GetProperty("gecerli").GetBoolean());
    }

    /// <summary>Faz 1 sürümündeki bir veritabanı, kayıtları kaybolmadan modüllü yapıya geçer.</summary>
    [Fact]
    public async Task Eski_veritabani_kayitlariyla_yukseltilir()
    {
        var database = $"hakedis_eski_{Guid.NewGuid():N}";
        var (project, contractor) = (Guid.NewGuid(), Guid.NewGuid());
        await platform.ExecuteAsync("postgres", $"CREATE DATABASE {database}");
        try
        {
            await using (var context = new ProgressPaymentDbContext(
                             new DbContextOptionsBuilder<ProgressPaymentDbContext>()
                                 .UseNpgsql(platform.ConnectionString(database), n => n.MigrationsHistoryTable("__EFMigrationsHistory", "public")).Options,
                             null!, null!))
                await context.GetService<IMigrator>().MigrateAsync("Faz1HesapProfili");

            var contract = Guid.NewGuid();
            await platform.ExecuteAsync(database, $"""
                INSERT INTO "Projeler" ("Id","Kod","Ad","Konum","CreatedAt","IsDeleted","IsActive") VALUES ('{project}','ESKI-01','Eski proje','İzmir',now(),false,true);
                INSERT INTO "Taseronlar" ("Id","Unvan","VergiNo","CreatedAt","IsDeleted","IsActive") VALUES ('{contractor}','Eski Taşeron','4444444444',now(),false,true);
                INSERT INTO "Sozlesmeler" ("Id","ProjeId","TaseronId","SozlesmeNo","Konu","SozlesmeTarihi","Durum","HesapModu","KdvOrani","AliciTuru",
                    "KdvTevkifatOrani","TevkifatKodu","TevkifatEsigiKdvDahil","StopajOrani","DamgaVergisiOrani","TeminatOrani","AvansTutari","AvansMahsupKatsayisi",
                    "GunlukGecikmeCezasiOrani","GecikmeCezasiTavanOrani","CreatedAt","IsDeleted","IsActive")
                VALUES ('{contract}','{project}','{contractor}','ESKI-S','İş','2025-01-01','Aktif','Kamu',0.2,'BelirlenmisAlici',0.4,'601',0,0.05,0.00948,0.03,0,1.5,0,0,now(),false,true);
                """);

            await using var app = platform.CreateApp(database);
            var client = new ApiClient(app.CreateClient());
            await client.PostAsync("/api/auth/demo", new { role = Roles.Admin });

            Assert.Equal("Eski proje", (await client.GetAsync($"/api/projects/{project}")).GetProperty("name").GetString());
            Assert.Equal("Eski Taşeron", (await client.GetAsync($"/api/taseronlar/{contractor}")).GetProperty("unvan").GetString());
            // Eski kamu sözleşmesi, yenisinin aldığı ödeme koşullarını alır.
            var kosullar = (await client.GetAsync($"/api/sozlesmeler/{contract}/kapanis")).GetProperty("odemeKosullari");
            Assert.Equal(15, kosullar.GetProperty("vadeGun").GetInt32());
            Assert.Equal("[\"Fatura\",\"SgkBorcuYoktur\",\"VergiBorcuYoktur\"]", kosullar.GetProperty("belgeler").GetRawText());
            // Veri varken demo örnekleri eklenmez.
            Assert.Equal(1, (await client.GetAsync("/api/projects")).GetProperty("totalCount").GetInt32());
            Assert.False(await platform.ScalarAsync<bool>(database, "SELECT to_regclass('public.\"Projeler\"') IS NOT NULL"));
        }
        finally
        {
            await platform.ExecuteAsync("postgres", $"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
        }
    }

    [Theory]
    [InlineData(typeof(ProgressPaymentDbContext))]
    [InlineData(typeof(ProjectsDbContext))]
    [InlineData(typeof(CatalogDbContext))]
    [InlineData(typeof(TakeoffDbContext))]
    [InlineData(typeof(TenderDbContext))]
    [InlineData(typeof(AppIdentityDbContext))]
    public void Model_ile_migrationlar_ayni(Type contextType)
    {
        using var scope = platform.App.Services.CreateScope();
        Assert.False(((DbContext)scope.ServiceProvider.GetRequiredService(contextType)).Database.HasPendingModelChanges());
    }
}
