using BuildingBlocks.Infrastructure.Outbox;
using ClosedXML.Excel;
using Microsoft.Extensions.DependencyInjection;
using Modules.Takeoff.Processing;
using Modules.Tender.Persistence;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class TenderTests(PlatformFixture platform)
{
    private const string Prices = "Poz No;Tanım;Birim;Birim Fiyat\n15.185.1005;Çelik borudan kalıp iskelesi;m³;48\n";

    [Fact]
    public async Task Hatali_teklif_aktarilmaz_duzeltilince_kalemler_taslak_sozlesmeye_gecer()
    {
        var (client, s) = await CompanyAsync("İhale A.Ş.");
        var tender = await CreateAsync(client, s.Project);
        await UploadAsync(client, tender, "teklif-cetveli.pdf");
        await UploadAsync(client, tender, "ihale-dokumani.pdf");
        await UploadAsync(client, tender, "teklif-hatali.xlsx", isOffer: true);

        var rules = Rules(await client.GetAsync($"/api/tenders/{tender}/report"));
        Assert.Superset(new HashSet<string> { "C4", "K1", "T1", "T2", "T3", "M1", "M2", "F1", "F2", "F3", "F4" }, rules.ToHashSet());
        var draft = await client.CreateAsync("/api/sozlesmeler", ApiClient.ContractBody(s.Project, s.Contractor, "KRES-01"));
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(client, tender, draft)).StatusCode);

        // Yeni teklif eskisinin yerine geçer.
        await UploadAsync(client, tender, "teklif-dogru.xlsx", isOffer: true);
        var report = await client.GetAsync($"/api/tenders/{tender}/report");
        Assert.DoesNotContain(Rules(report), r => r.StartsWith('F'));
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(client, tender, s.Contract)).StatusCode); // kalemi olan, aktif sözleşme
        Assert.True((await SendAsync(client, tender, draft)).IsSuccessStatusCode);
        await ProcessOutboxAsync();
        await ProcessOutboxAsync();

        var contract = await client.GetAsync($"/api/sozlesmeler/{draft}");
        Assert.Equal("Taslak", contract.GetProperty("durum").GetString());
        Assert.Equal(12, contract.GetProperty("kalemler").GetArrayLength());
        Assert.Equal(report.GetProperty("offer").GetProperty("calculatedTotal").GetDecimal(), contract.GetProperty("sozlesmeBedeli").GetDecimal());

        // Aktarılan ihale artık değişmez.
        Assert.False((await SendAsync(client, tender, draft)).IsSuccessStatusCode);
        Assert.False((await client.Http.DeleteAsync($"/api/tenders/{tender}")).IsSuccessStatusCode);
        Assert.False((await RawUploadAsync(client, tender, "teklif-hatali.xlsx", Sample("teklif-hatali.xlsx"), true)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Fiyat_disi_unsur_kaydedilir_rapor_excel_olarak_iner_ve_ihale_silinir()
    {
        var (client, s) = await CompanyAsync("Rapor İhale A.Ş.");
        var tender = await CreateAsync(client, s.Project);
        await UploadAsync(client, tender, "teklif-cetveli.pdf");
        await UploadAsync(client, tender, "teklif-dogru.xlsx", isOffer: true);
        object Update(decimal min, decimal max) => new { name = "Kreş", registrationNo = (string?)null, priceDate = "2026-06-01", bands = new[] { new { item = "15.150.1006", minPercent = min, maxPercent = max, points = 3 } } };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.Http.PutAsJsonAsync($"/api/tenders/{tender}", Update(20, 10))).StatusCode);
        await client.PutAsync($"/api/tenders/{tender}", Update(0.1m, 0.2m));
        Assert.Contains("F8", Rules(await client.GetAsync($"/api/tenders/{tender}/report")));

        using var workbook = new XLWorkbook(await client.Http.GetStreamAsync($"/api/tenders/{tender}/excel"));
        Assert.Equal(["Bulgular", "Şartname bilgileri", "Cetvel"], workbook.Worksheets.Select(w => w.Name));
        Assert.Equal(13, workbook.Worksheet(3).RowsUsed().Count());

        Assert.True((await client.Http.DeleteAsync($"/api/tenders/{tender}")).IsSuccessStatusCode);
        Assert.Empty((await client.GetAsync("/api/tenders")).EnumerateArray());
        Assert.Equal(0L, await platform.ScalarAsync<long>($"""SELECT count(*) FROM tender."Documents" WHERE "TenderId" = '{tender}'"""));
    }

    [Fact]
    public async Task Baska_firmanin_ihalesi_gorunmez_yetkisiz_rol_ve_gecersiz_dosya_reddedilir()
    {
        var (owner, s) = await CompanyAsync("Sahip İhale A.Ş.");
        var tender = await CreateAsync(owner, s.Project);
        var document = await UploadAsync(owner, tender, "teklif-cetveli.pdf");

        var stranger = await platform.RegisterCompanyAsync("Yabancı İhale A.Ş.");
        Assert.Empty((await stranger.GetAsync("/api/tenders")).EnumerateArray());
        foreach (var path in new[] { $"{tender}/report", $"{tender}/excel", $"documents/{document}/file" })
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.GetAsync($"/api/tenders/{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.DeleteAsync($"/api/tenders/{tender}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.DeleteAsync($"/api/tenders/documents/{document}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RawUploadAsync(stranger, tender, "x.pdf", Sample("ihale-dokumani.pdf"), false)).StatusCode);

        var site = await platform.InviteAsync(owner, "Site");
        Assert.Equal(HttpStatusCode.OK, (await site.Http.GetAsync($"/api/tenders/{tender}/report")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await RawUploadAsync(site, tender, "x.pdf", Sample("ihale-dokumani.pdf"), false)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await RawUploadAsync(owner, tender, "x.pdf", "<html>"u8.ToArray(), false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RawUploadAsync(owner, tender, "x.exe", "MZ"u8.ToArray(), false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RawUploadAsync(owner, tender, "x.pdf", Encoding.ASCII.GetBytes("%PDF-1.7 bozuk"), false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RawUploadAsync(owner, tender, "x.xlsx", "PK bozuk"u8.ToArray(), false)).StatusCode);
        Assert.False((await RawUploadAsync(owner, tender, "ayni.pdf", Sample("teklif-cetveli.pdf"), false)).IsSuccessStatusCode); // aynı dosya
        Assert.Equal(HttpStatusCode.BadRequest, (await RawUploadAsync(owner, tender, "teklif.csv", "ad;soyad\na;b"u8.ToArray(), true)).StatusCode); // cetvelsiz teklif
        Assert.Single((await owner.GetAsync("/api/tenders"))[0].GetProperty("documents").EnumerateArray());
    }

    /// <summary>Örnek ihale ile örnek model ayrı işlerdir; sayıların uyması değil, iki modülün doğru birleşmesi denetlenir.</summary>
    [Fact]
    public async Task Cetvel_miktarlari_ifc_metrajiyla_karsilastirilir()
    {
        var (client, s) = await CompanyAsync("Karşılaştırma A.Ş.");
        await client.PostAsync("/api/takeoff/mapping-rules/starter");
        var tender = await CreateAsync(client, s.Project);
        await UploadAsync(client, tender, "teklif-cetveli.pdf");
        await UploadAsync(client, tender, "teklif-dogru.xlsx", isOffer: true);
        var model = await client.CreateAsync("/api/takeoff/models", new { projectId = s.Project, name = "Statik" });
        var revisions = new List<Guid>();
        foreach (var rev in new[] { "A", "B" })
        {
            var response = await client.UploadAsync($"/api/takeoff/models/{model}/revisions", $"{rev}.ifc", TakeoffTests.SampleFile($"bina_rev{rev}.ifc"), ("label", $"Rev {rev}"));
            revisions.Add(await response.Content.ReadFromJsonAsync<Guid>());
        }
        var url = $"/api/tenders/{tender}/model-comparison";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.Http.GetAsync($"{url}?revisionId={revisions[0]}")).StatusCode); // henüz okunmadı
        while (await platform.App.Services.GetRequiredService<RevisionProcessor>().ProcessNextAsync()) { }

        var comparison = await client.GetAsync($"{url}?revisionId={revisions[0]}");
        var rows = comparison.GetProperty("rows").EnumerateArray().ToDictionary(r => r.GetProperty("label").GetString()!);
        var concrete = rows["15.150.1006"];
        Assert.Equal((640m, 116.415m, "TenderHigher"), (concrete.GetProperty("tenderQuantity").GetDecimal(), concrete.GetProperty("modelQuantity").GetDecimal(), concrete.GetProperty("status").GetString()));
        Assert.Equal((116.415m - 640) * 3310, concrete.GetProperty("amountDifference").GetDecimal()); // teklif fiyatı
        Assert.Equal("OnlyTender", rows["15.120.1101"].GetProperty("status").GetString());
        Assert.Equal("OnlyModel", rows["15.160.1004"].GetProperty("status").GetString());
        Assert.Contains("15.160.1003", rows["15.160.1004"].GetProperty("note").GetString());
        Assert.Equal(138, comparison.GetProperty("models")[0].GetProperty("elementCount").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await client.Http.GetAsync(url)).StatusCode); // revizyon seçilmedi
        Assert.Equal(HttpStatusCode.BadRequest, (await client.Http.GetAsync($"{url}?revisionId={revisions[0]}&revisionId={revisions[1]}")).StatusCode); // bina iki kez sayılırdı
        using var workbook = new XLWorkbook(await client.Http.GetStreamAsync($"/api/tenders/{tender}/excel?revisionId={revisions[0]}"));
        Assert.Equal("Model karşılaştırması", workbook.Worksheets.Last().Name);

        // Rev B'ye göre yazılmış cetvel: konan eksikler tam olarak bulunur (datasets/ihale/README.md).
        var matching = await CreateAsync(client, s.Project);
        await UploadAsync(client, matching, "konut-cetveli.csv");
        var found = (await client.GetAsync($"/api/tenders/{matching}/model-comparison?revisionId={revisions[1]}")).GetProperty("rows").EnumerateArray();
        Assert.Equal(
            [("15.150.1006", "Match"), ("15.160.1004", "TenderHigher"), ("15.180.1003", "TenderLower"), ("15.220.1012", "OnlyModel"), ("15.120.1101", "OnlyTender")],
            found.Select(r => (r.GetProperty("label").GetString()!, r.GetProperty("status").GetString()!)).OrderBy(r => r.Item2 == "OnlyTender").ThenBy(r => r.Item1));

        // Başka projenin veya başka firmanın modeli kullanılamaz.
        var otherProject = await client.CreateAsync("/api/projects", new { code = "BASKA", name = "Başka proje", location = "Ankara", startDate = "2026-01-01" });
        var otherTender = await CreateAsync(client, otherProject);
        Assert.Equal(HttpStatusCode.NotFound, (await client.Http.GetAsync($"/api/tenders/{otherTender}/model-comparison?revisionId={revisions[0]}")).StatusCode);
        var (stranger, t) = await CompanyAsync("Yabancı Karşılaştırma A.Ş.");
        var strangerTender = await CreateAsync(stranger, t.Project);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.GetAsync($"/api/tenders/{strangerTender}/model-comparison?revisionId={revisions[0]}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Http.GetAsync($"{url}?revisionId={revisions[0]}")).StatusCode);
    }

    private async Task<(ApiClient, Scenario)> CompanyAsync(string name)
    {
        var client = await platform.RegisterCompanyAsync(name);
        (await client.UploadAsync("/api/catalog/books", "fiyat.csv", Encoding.UTF8.GetBytes(Prices), ("name", "Liste"), ("validFrom", "2026-01-01"))).EnsureSuccessStatusCode();
        return (client, await client.CreateScenarioAsync());
    }

    private static Task<Guid> CreateAsync(ApiClient client, Guid project) =>
        client.CreateAsync("/api/tenders", new { projectId = project, name = "Kreş", registrationNo = "2026/1", priceDate = "2026-06-01" });

    private static async Task<Guid> UploadAsync(ApiClient client, Guid tender, string file, bool isOffer = false)
    {
        var response = await RawUploadAsync(client, tender, file, Sample(file), isOffer);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static Task<HttpResponseMessage> RawUploadAsync(ApiClient client, Guid tender, string name, byte[] content, bool isOffer) =>
        client.UploadAsync($"/api/tenders/{tender}/documents", name, content, ("isOffer", isOffer ? "true" : "false"));

    private static Task<HttpResponseMessage> SendAsync(ApiClient client, Guid tender, Guid contract) =>
        client.Http.PostAsJsonAsync($"/api/tenders/{tender}/contract", new { contractId = contract });

    private async Task ProcessOutboxAsync()
    {
        await using var scope = platform.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OutboxProcessor<TenderDbContext>>().ProcessAsync();
    }

    private static List<string> Rules(JsonElement report) => report.GetProperty("findings").EnumerateArray().Select(f => f.GetProperty("rule").GetString()!).ToList();

    private static byte[] Sample(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "ihale", name));
}
