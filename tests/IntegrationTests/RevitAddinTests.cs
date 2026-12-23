using Addins.Revit;
using BuildingBlocks.Application.Security;
using Microsoft.Extensions.DependencyInjection;
using Modules.Takeoff.Ifc;
using Modules.Takeoff.Processing;
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

/// <summary>Eklentinin istemcisi gerçek API'ye bağlanır; iki taraftaki JSON sözleşmesinin uyumunu da bu testler korur.</summary>
[Collection(PlatformCollection.Name)]
public class RevitAddinTests(PlatformFixture platform)
{
    private const double Foot = 0.3048;

    private static readonly Dictionary<string, string> Categories = new()
    {
        ["IfcWall"] = "OST_Walls", ["IfcSlab"] = "OST_Floors", ["IfcColumn"] = "OST_StructuralColumns", ["IfcBeam"] = "OST_StructuralFraming",
        ["IfcFooting"] = "OST_StructuralFoundation", ["IfcDoor"] = "OST_Doors", ["IfcWindow"] = "OST_Windows"
    };

    /// <summary>
    /// Örnek bina, Revit'ten okunmuş gibi feet birimiyle gönderilir. Aynı binanın IFC dosyasından bilinen sonuçlar beklenir:
    /// tek fark, geometri isteyen kalıbın hesaplanamamasıdır (datasets/ihale/README.md).
    /// </summary>
    [Fact]
    public async Task Acik_model_cetvelle_karsilastirilir_ve_elemanlar_secilebilir()
    {
        var (admin, tender) = await TenderAsync("Eklenti A.Ş.");
        var model = SampleBuilding();
        using var addin = new HakedisClient(admin.Http);
        Assert.Equal(tender, Assert.Single(await addin.GetTendersAsync()).Id);

        var result = await addin.CompareAsync(tender, "Örnek bina.rvt", model.Elements);
        var rows = result.Comparison.Rows.ToDictionary(r => r.Label);
        Assert.Equal(ComparisonStatus.Match, rows["15.150.1006"].Status);
        Assert.InRange(rows["15.150.1006"].ModelQuantity!.Value, 117 * 0.95m, 117 * 1.05m);
        Assert.Equal(ComparisonStatus.TenderHigher, rows["15.160.1004"].Status);
        Assert.Equal(ComparisonStatus.OnlyModel, rows["15.220.1012"].Status);
        Assert.Equal(ComparisonStatus.OnlyTender, rows["15.120.1101"].Status);
        // "Modelde yok" denseydi yanlış olurdu: betonarme elemanlar var, yalnız alanları hesaplanamadı.
        Assert.Equal(ComparisonStatus.NotComparable, rows["15.180.1003"].Status);
        Assert.Contains("miktarı alınamadı", rows["15.180.1003"].Note);

        var selection = new ComparisonSelection(result, model.ElementIds);
        Assert.NotEmpty(selection.ElementsOf(rows["15.150.1006"]));
        Assert.Equal(selection.ElementsOf(rows["15.150.1006"]).Order(), selection.ElementsOf(rows["15.180.1003"]).Order());
        Assert.Empty(selection.ElementsOf(rows["15.120.1101"]));

        // Karşılaştırma hiçbir şey kaydetmez.
        Assert.Equal(0, (await admin.GetAsync("/api/takeoff/models")).GetArrayLength());
    }

    [Fact]
    public async Task Ayni_binanin_ifc_metraji_ile_ayni_miktarlar_cikar()
    {
        var (admin, tender) = await TenderAsync("Eşitlik A.Ş.");
        var project = (await admin.GetAsync("/api/tenders"))[0].GetProperty("projectId").GetGuid();
        var modelId = await admin.CreateAsync("/api/takeoff/models", new { projectId = project, name = "Statik" });
        var upload = await admin.UploadAsync($"/api/takeoff/models/{modelId}/revisions", "b.ifc", TakeoffTests.SampleFile("bina_revB.ifc"), ("label", "Rev B"));
        var revision = await upload.Content.ReadFromJsonAsync<Guid>();
        while (await platform.App.Services.GetRequiredService<RevisionProcessor>().ProcessNextAsync()) { }

        var ifc = (await admin.GetAsync($"/api/tenders/{tender}/model-comparison?revisionId={revision}")).GetProperty("rows").EnumerateArray()
            .ToDictionary(r => r.GetProperty("label").GetString()!, r => r.GetProperty("modelQuantity"));
        using var addin = new HakedisClient(admin.Http);
        var live = (await addin.CompareAsync(tender, "Bina", SampleBuilding().Elements)).Comparison.Rows;
        foreach (var code in new[] { "15.150.1006", "15.160.1004", "15.220.1012" })
            // Metre → feet → metre çevrimi ve eleman bazında yuvarlama binde birlik fark bırakabilir.
            Assert.InRange(live.Single(r => r.Label == code).ModelQuantity!.Value - ifc[code].GetDecimal(), -0.01m, 0.01m);
    }

    [Fact]
    public async Task Giris_yapilir_hatali_istek_ve_baska_firma_reddedilir()
    {
        var (admin, tender) = await TenderAsync("Giriş A.Ş.");
        var email = $"{Guid.NewGuid():N}@test.invalid";
        await platform.InviteAsync(admin, Roles.Site, email);
        using var addin = new HakedisClient(platform.App.CreateClient());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Assert.ThrowsAsync<HakedisApiException>(() => addin.GetTendersAsync())).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Assert.ThrowsAsync<HakedisApiException>(() => addin.LoginAsync(email, "yanlış"))).Status);
        await addin.LoginAsync(email, PlatformFixture.TestPassword);
        Assert.Single(await addin.GetTendersAsync());

        Assert.Equal("Modelde karşılaştırılacak eleman yok.", (await Assert.ThrowsAsync<HakedisApiException>(() => addin.CompareAsync(tender, "Boş", []))).Message);
        var broken = SampleBuilding().Elements[0] with { GlobalId = "kısa" };
        Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<HakedisApiException>(() => addin.CompareAsync(tender, "Bozuk", [broken]))).Status);

        using var stranger = new HakedisClient((await platform.RegisterCompanyAsync("Yabancı Eklenti A.Ş.")).Http);
        Assert.Empty(await stranger.GetTendersAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<HakedisApiException>(() => stranger.CompareAsync(tender, "Bina", SampleBuilding().Elements))).Status);
    }

    private async Task<(ApiClient, Guid)> TenderAsync(string company)
    {
        var admin = await platform.RegisterCompanyAsync(company);
        var project = await admin.CreateAsync("/api/projects", new { code = "KONUT", name = "Konut", location = "Ankara", startDate = "2026-01-01" });
        await admin.PostAsync("/api/takeoff/mapping-rules/starter");
        var tender = await admin.CreateAsync("/api/tenders", new { projectId = project, name = "Konut", priceDate = "2026-07-01" });
        var file = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "ihale", "konut-cetveli.csv"));
        (await admin.UploadAsync($"/api/tenders/{tender}/documents", "konut-cetveli.csv", file, ("isOffer", "false"))).EnsureSuccessStatusCode();
        return (admin, tender);
    }

    private static ConvertedModel SampleBuilding()
    {
        using var file = new MemoryStream(TakeoffTests.SampleFile("bina_revB.ifc"));
        var id = 1000;
        return ElementConverter.Convert(IfcReader.Read(file).Elements.Select(e => new RevitElementData
        {
            ExportId = Guid.NewGuid(), ElementId = id++, Category = Categories.GetValueOrDefault(e.IfcClass, "OST_GenericModel"),
            IfcExportAs = $"{e.IfcClass}{(e.PredefinedType is null ? null : "." + e.PredefinedType)}",
            FamilyName = "Örnek", TypeName = e.TypeName, Level = e.Storey, LevelElevation = (double?)e.StoreyElevation / Foot,
            Materials = [.. e.Materials?.Split("; ") ?? [], .. e.ConcreteClass is null ? Array.Empty<string>() : [e.ConcreteClass]],
            ClassificationCode = e.ClassificationCode,
            Volume = Of(e, "NetVolume") / Math.Pow(Foot, 3), Length = Of(e, "Length") / Foot,
            Area = (Of(e, "NetSideArea") ?? Of(e, "NetArea")) / Math.Pow(Foot, 2)
        }));

        static double? Of(Modules.Takeoff.Domain.ModelElement e, string name) => e.Quantities.TryGetValue(name, out var value) ? (double)value : null;
    }
}
