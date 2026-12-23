using BuildingBlocks.Infrastructure.Outbox;
using ClosedXML.Excel;
using Microsoft.Extensions.DependencyInjection;
using Modules.Takeoff.Persistence;
using Modules.Takeoff.Processing;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class TakeoffTests(PlatformFixture platform)
{
    private const string Prices = """
        Poz No;Tanım;Birim;Birim Fiyat
        15.150.1006;C30/37 beton;m³;3200
        15.180.1003;Kalıp;m²;560
        15.160.1004;Nervürlü demir;ton;33800
        15.220.1012;Tuğla duvar;m²;610
        """;

    [Fact]
    public async Task Iki_revizyon_yuklenir_farki_onaylaninca_is_degisikligi_taslagi_ve_hakedis_metraji_olur()
    {
        var (client, s) = await CompanyAsync("Metraj A.Ş.");
        var model = await client.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var (revA, revB) = (await UploadAsync(client, model, "Rev A", "bina_revA.ifc"), await UploadAsync(client, model, "Rev B", "bina_revB.ifc"));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.Http.GetAsync($"/api/takeoff/revisions/{revA}")).StatusCode); // henüz okunmadı
        await ProcessAsync();

        var takeoff = await client.GetAsync($"/api/takeoff/revisions/{revA}?priceDate=2026-06-01");
        Assert.Equal("Done", takeoff.GetProperty("revision").GetProperty("geometryStatus").GetString());
        Assert.Equal(100, takeoff.GetProperty("revision").GetProperty("readiness").GetProperty("score").GetInt32());
        Assert.False(takeoff.GetProperty("measurementRules").GetProperty("isVerified").GetBoolean());
        // Kural eklenmeden bütün elemanlar eksik listesinde; eklenince yalnız pencereler kalır.
        Assert.Equal(138, takeoff.GetProperty("unmapped").EnumerateArray().Sum(u => u.GetProperty("count").GetInt32()));
        Assert.Equal(9, (await client.SendAsync(HttpMethod.Post, "/api/takeoff/mapping-rules/starter", new { })).GetInt32());
        Assert.Equal(0, (await client.SendAsync(HttpMethod.Post, "/api/takeoff/mapping-rules/starter", new { })).GetInt32());
        takeoff = await client.GetAsync($"/api/takeoff/revisions/{revA}?priceDate=2026-06-01");
        Assert.Equal("IfcWindow", takeoff.GetProperty("unmapped").EnumerateArray().Single().GetProperty("ifcClass").GetString());
        Assert.Equal(116.415m, Total(takeoff.GetProperty("totals"), "15.150.1006", "quantity"));

        // Pencere tipi "metraja girmez" işaretlenince eksik listesi boşalır.
        await client.PutAsync("/api/takeoff/type-mappings", new { ifcClass = "IfcWindow", typeName = "", items = Array.Empty<object>(), excluded = true });
        takeoff = await client.GetAsync($"/api/takeoff/revisions/{revA}?priceDate=2026-06-01");
        Assert.Empty(takeoff.GetProperty("unmapped").EnumerateArray());

        // Fiyat listesi 2026-01-01'den geçerli: öncesinde tutar yoktur.
        Assert.Equal(0, (await client.GetAsync($"/api/takeoff/revisions/{revA}?priceDate=2025-06-01")).GetProperty("totalAmount").GetDecimal());

        var diff = await client.GetAsync($"/api/takeoff/revisions/{revB}/diff?baseId={revA}&priceDate=2026-06-01");
        var candidate = diff.GetProperty("candidates").EnumerateArray().Single();
        await client.PutAsync("/api/takeoff/matches", new
        {
            baseId = revA, targetId = revB, isSame = true,
            baseGlobalId = candidate.GetProperty("base").GetProperty("globalId").GetString(),
            targetGlobalId = candidate.GetProperty("target").GetProperty("globalId").GetString()
        });
        diff = await client.GetAsync($"/api/takeoff/revisions/{revB}/diff?baseId={revA}&priceDate=2026-06-01");
        Assert.Empty(diff.GetProperty("candidates").EnumerateArray());
        Assert.Equal(["Added", "Deleted", "Changed", "Affected"], diff.GetProperty("changes").EnumerateArray().Select(c => c.GetProperty("kind").GetString()).Distinct());
        var concrete = Total(diff.GetProperty("pozs"), "15.150.1006", "quantityChange");
        Assert.Equal(1.026m - 0.456m + 2 * (0.394m - 0.403m) + 2 * (0.35m - 0.359m), concrete);
        Assert.Equal(-(11.5m + 1.8m), Total(diff.GetProperty("pozs"), "15.220.1012", "quantityChange"));

        await client.PostAsync($"/api/takeoff/revisions/{revB}/approve", new { contractId = s.Contract, baseRevisionId = revA, priceDate = "2026-06-01" });
        await ProcessOutboxAsync();
        await ProcessOutboxAsync();
        var draft = (await client.GetAsync($"/api/sozlesmeler/{s.Contract}/is-degisiklikleri")).EnumerateArray().Single();
        Assert.Equal(($"takeoff:{revB}", "Taslak"), (draft.GetProperty("kaynakRef").GetString(), draft.GetProperty("durum").GetString()));
        var rows = draft.GetProperty("satirlar").EnumerateArray().ToDictionary(r => r.GetProperty("pozNo").GetString()!);
        Assert.Equal((concrete, 1000m, false), (rows["15.150.1006"].GetProperty("miktarFarki").GetDecimal(),
            rows["15.150.1006"].GetProperty("birimFiyat").GetDecimal(), rows["15.150.1006"].GetProperty("yeniPoz").GetBoolean())); // sözleşme fiyatı
        Assert.True(rows["15.180.1003"].GetProperty("yeniPoz").GetBoolean());
        Assert.DoesNotContain("15.220.1012", rows.Keys); // sözleşmede olmayan poz eksiltilemez
        Assert.Contains("15.220.1012", draft.GetProperty("gerekce").GetString());

        // Hakedişin metraj cetveline aktarılacak satırlar onay anındaki kopyadan gelir; kural silinse de değişmez.
        foreach (var rule in (await client.GetAsync("/api/takeoff/mapping-rules")).EnumerateArray())
            await client.Http.DeleteAsync($"/api/takeoff/mapping-rules/{rule.GetProperty("id").GetGuid()}");
        var measurement = await client.GetAsync($"/api/takeoff/contracts/{s.Contract}/measurement?pozCode=15.150.1006");
        Assert.Equal(116.415m + concrete, measurement.GetProperty("lines").EnumerateArray().Sum(l => l.GetProperty("quantity").GetDecimal()));

        Assert.False((await client.Http.DeleteAsync($"/api/takeoff/revisions/{revB}")).IsSuccessStatusCode);
        Assert.False((await client.Http.DeleteAsync($"/api/takeoff/models/{model}")).IsSuccessStatusCode);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.PostAsync($"/api/takeoff/revisions/{revB}/approve", new { contractId = s.Contract, priceDate = "2026-06-01" }));
    }

    [Fact]
    public async Task Metraj_cetveli_excel_olarak_iner()
    {
        var (client, s) = await CompanyAsync("Excel Metraj A.Ş.");
        await client.PostAsync("/api/takeoff/mapping-rules/starter");
        var model = await client.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var revision = await UploadAsync(client, model, "Rev A", "bina_revA.ifc");
        await ProcessAsync();

        using var workbook = new XLWorkbook(await client.Http.GetStreamAsync($"/api/takeoff/revisions/{revision}/excel?priceDate=2026-06-01"));
        Assert.Equal(["Keşif Özeti", "Metraj Cetveli", "Eksikler"], workbook.Worksheets.Select(w => w.Name));
        var concrete = workbook.Worksheet(1).RowsUsed().Single(r => r.Cell(1).GetString() == "15.150.1006");
        Assert.Equal(116.415m * 3200, concrete.Cell(6).GetValue<decimal>());
        Assert.Contains(workbook.Worksheet(2).RowsUsed(), r => r.Cell(3).GetString() == "Zemin Kat toplamı");
    }

    [Fact]
    public async Task Eksikler_ve_revizyon_farki_bcf_olarak_iner()
    {
        var (client, s) = await CompanyAsync("BCF A.Ş.");
        await client.PostAsync("/api/takeoff/mapping-rules/starter");
        var model = await client.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var (revA, revB) = (await UploadAsync(client, model, "Rev A", "bina_revA.ifc"), await UploadAsync(client, model, "Rev B", "bina_revB.ifc"));
        await ProcessAsync();

        async Task<int> TopicsAsync(string query)
        {
            var response = await client.Http.GetAsync($"/api/takeoff/revisions/{query}");
            response.EnsureSuccessStatusCode();
            Assert.EndsWith(".bcf", response.Content.Headers.ContentDisposition!.FileNameStar);
            using var zip = new System.IO.Compression.ZipArchive(await response.Content.ReadAsStreamAsync());
            return zip.Entries.Count(e => e.Name == "markup.bcf");
        }
        Assert.Equal(1, await TopicsAsync($"{revA}/bcf?priceDate=2026-06-01")); // yalnız pencereler
        Assert.True(await TopicsAsync($"{revB}/bcf?baseId={revA}&priceDate=2026-06-01") >= 3);

        // Pencereler metraj dışı bırakılınca bildirilecek sorun kalmaz.
        await client.PutAsync("/api/takeoff/type-mappings", new { ifcClass = "IfcWindow", typeName = "", items = Array.Empty<object>(), excluded = true });
        Assert.Equal(HttpStatusCode.BadRequest, (await client.Http.GetAsync($"/api/takeoff/revisions/{revA}/bcf?priceDate=2026-06-01")).StatusCode);
    }

    [Fact]
    public async Task Baska_firmanin_modeli_gorunmez_ve_yetkisiz_rol_yukleyemez()
    {
        var (owner, s) = await CompanyAsync("Sahip Model A.Ş.");
        var model = await owner.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var revision = await UploadAsync(owner, model, "Rev A", "bina_revA.ifc");
        await ProcessAsync();

        var stranger = await platform.RegisterCompanyAsync("Yabancı Model A.Ş.");
        Assert.Empty((await stranger.GetAsync("/api/takeoff/models")).EnumerateArray());
        foreach (var path in new[] { "", "/file", "/excel", "/bcf", $"/bcf?baseId={revision}", $"/diff?baseId={revision}" })
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.GetAsync($"/api/takeoff/revisions/{revision}{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.DeleteAsync($"/api/takeoff/models/{model}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.UploadAsync($"/api/takeoff/models/{model}/revisions", "x.ifc", SampleFile("bina_revB.ifc"), ("label", "X"))).StatusCode);

        var site = await platform.InviteAsync(owner, "Site");
        Assert.Equal(HttpStatusCode.OK, (await site.Http.GetAsync($"/api/takeoff/revisions/{revision}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await site.UploadAsync($"/api/takeoff/models/{model}/revisions", "x.ifc", SampleFile("bina_revB.ifc"), ("label", "X"))).StatusCode);
        var office = await platform.InviteAsync(owner, "TechnicalOffice");
        Assert.Equal(HttpStatusCode.Forbidden, (await office.Http.PostAsJsonAsync($"/api/takeoff/revisions/{revision}/approve", new { contractId = s.Contract, priceDate = "2026-06-01" })).StatusCode);
    }

    [Fact]
    public async Task Gecersiz_dosya_reddedilir_bozuk_model_hatali_gorunur_geometri_servisi_kapaliyken_metraj_calisir()
    {
        var (client, s) = await CompanyAsync("Hatalı Model A.Ş.");
        await client.PostAsync("/api/takeoff/mapping-rules/starter");
        var model = await client.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var url = $"/api/takeoff/models/{model}/revisions";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.UploadAsync(url, "a.ifc", "PK zip"u8.ToArray(), ("label", "X"))).StatusCode);

        var broken = await UploadAsync(client, model, "Bozuk", "bina_revA.ifc", half: true);
        platform.Geometry.Fail = true;
        try
        {
            var revision = await UploadAsync(client, model, "Rev A", "bina_revA.ifc");
            Assert.False((await client.UploadAsync(url, "ayni.ifc", SampleFile("bina_revA.ifc"), ("label", "Kopya"))).IsSuccessStatusCode);
            await ProcessAsync();

            var revisions = (await client.GetAsync("/api/takeoff/models"))[0].GetProperty("revisions").EnumerateArray().ToDictionary(r => r.GetProperty("id").GetGuid());
            Assert.Equal("Failed", revisions[broken].GetProperty("status").GetString());
            Assert.Contains("yarım", revisions[broken].GetProperty("error").GetString());

            var takeoff = await client.GetAsync($"/api/takeoff/revisions/{revision}?priceDate=2026-06-01");
            Assert.Equal("Failed", takeoff.GetProperty("revision").GetProperty("geometryStatus").GetString());
            Assert.Equal(116.415m, Total(takeoff.GetProperty("totals"), "15.150.1006", "quantity")); // modeldeki miktarlardan
            Assert.DoesNotContain(takeoff.GetProperty("totals").EnumerateArray(), t => t.GetProperty("pozCode").GetString() == "15.180.1003"); // kalıp geometri ister

            platform.Geometry.Fail = false;
            await client.PostAsync($"/api/takeoff/revisions/{revision}/reprocess");
            await ProcessAsync();
            takeoff = await client.GetAsync($"/api/takeoff/revisions/{revision}?priceDate=2026-06-01");
            // Katta kolon 51,745 + kiriş 70,49 + döşeme 131,73; temel yanları 38,40
            Assert.Equal(3 * (51.745 + 70.49 + 131.73) + 38.4, (double)Total(takeoff.GetProperty("totals"), "15.180.1003", "quantity"), 0.05);
        }
        finally { platform.Geometry.Fail = false; }
    }

    /// <summary>Sonuç döndürmeyen komutlar da doğrulamadan geçer.</summary>
    [Fact]
    public async Task Gecersiz_tip_eslemesi_reddedilir()
    {
        var (client, _) = await CompanyAsync("Geçersiz Eşleme A.Ş.");
        var response = await client.Http.PutAsJsonAsync("/api/takeoff/type-mappings", new { ifcClass = "", typeName = "", items = Array.Empty<object>(), excluded = true });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("IfcClass", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Okurken_kapanan_programin_isi_suresi_dolunca_yeniden_alinir()
    {
        var (client, s) = await CompanyAsync("Yarım İş A.Ş.");
        var model = await client.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var revision = await UploadAsync(client, model, "Rev A", "bina_revA.ifc");
        async Task<string> StatusAfterAsync(string age, int attempts)
        {
            await platform.ExecuteAsync($"""UPDATE takeoff."ModelRevisions" SET "Status" = 'Reading', "Attempts" = {attempts}, "ReadingStartedAt" = now() - interval '{age}' WHERE "Id" = '{revision}'""");
            await ProcessAsync();
            return await platform.ScalarAsync<string>($"""SELECT "Status" FROM takeoff."ModelRevisions" WHERE "Id" = '{revision}'""");
        }
        Assert.Equal("Reading", await StatusAfterAsync("1 minute", 1)); // başka bir kopya hâlâ okuyor olabilir
        Assert.Equal("Failed", await StatusAfterAsync("2 hours", 3));
        Assert.Equal("Ready", await StatusAfterAsync("2 hours", 1));
    }

    private async Task<(ApiClient, Scenario)> CompanyAsync(string name)
    {
        var client = await platform.RegisterCompanyAsync(name);
        (await client.UploadAsync("/api/catalog/books", "fiyat.csv", Encoding.UTF8.GetBytes(Prices), ("name", "Liste"), ("validFrom", "2026-01-01"))).EnsureSuccessStatusCode();
        return (client, await client.CreateScenarioAsync());
    }

    private static async Task<Guid> UploadAsync(ApiClient client, Guid model, string label, string file, bool half = false)
    {
        var content = SampleFile(file);
        var response = await client.UploadAsync($"/api/takeoff/models/{model}/revisions", file, half ? content[..(content.Length / 2)] : content, ("label", label));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private async Task ProcessAsync()
    {
        while (await platform.App.Services.GetRequiredService<RevisionProcessor>().ProcessNextAsync()) { }
    }

    private async Task ProcessOutboxAsync()
    {
        await using var scope = platform.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OutboxProcessor<TakeoffDbContext>>().ProcessAsync();
    }

    private static decimal Total(JsonElement rows, string pozCode, string property) =>
        rows.EnumerateArray().Single(t => t.GetProperty("pozCode").GetString() == pozCode).GetProperty(property).GetDecimal();

    internal static byte[] SampleFile(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "ifc", name));
}

/// <summary>aec-worker yerine, örnek modeller için kaydedilmiş çıktısını döndürür (datasets/ifc/*.analysis.json).</summary>
public class RecordedGeometry : IGeometryAnalyzer
{
    public bool Fail { get; set; }

    public async Task<WorkerAnalysis?> AnalyzeAsync(Stream ifc, CancellationToken cancellationToken)
    {
        if (Fail) throw new HttpRequestException("servis kapalı");
        var text = await new StreamReader(ifc).ReadToEndAsync(cancellationToken);
        var rev = text.Contains("bina_revB.ifc") ? "B" : "A";
        return JsonSerializer.Deserialize<WorkerAnalysis>(TakeoffTests.SampleFile($"bina_rev{rev}.analysis.json"), JsonSerializerOptions.Web)!;
    }
}
