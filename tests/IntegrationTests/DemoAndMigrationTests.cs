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

        Assert.Equal(2, (await demo.GetAsync("/api/projects")).GetProperty("totalCount").GetInt32());
        Assert.Equal(3, (await demo.GetAsync("/api/sozlesmeler")).GetProperty("totalCount").GetInt32());
        Assert.Equal(30, (await demo.GetAsync("/api/catalog/prices?date=2026-03-01")).GetProperty("totalCount").GetInt32());
        Assert.Equal(2, (await demo.GetAsync("/api/takeoff/models"))[0].GetProperty("revisions").GetArrayLength());
        Assert.Equal(1, (await other.GetAsync("/api/sozlesmeler")).GetProperty("totalCount").GetInt32());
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
