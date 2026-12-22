using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class TenantIsolationTests(PlatformFixture platform)
{
    [Fact]
    public async Task B_firmasi_A_firmasinin_hicbir_kaydini_goremez()
    {
        var a = await platform.RegisterCompanyAsync("A İnşaat");
        var b = await platform.RegisterCompanyAsync("B İnşaat");
        var s = await a.CreateScenarioAsync();

        foreach (var url in new[]
                 {
                     $"/api/projects/{s.Project}", $"/api/taseronlar/{s.Contractor}", $"/api/sozlesmeler/{s.Contract}",
                     $"/api/hakedisler/{s.Payment}", $"/api/hakedisler/{s.Payment}/rapor?format=Pdf"
                 })
        {
            Assert.Equal(HttpStatusCode.OK, (await a.Http.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.Http.GetAsync(url)).StatusCode);
        }

        foreach (var url in new[]
                 {
                     "/api/projects", "/api/taseronlar", "/api/sozlesmeler", $"/api/sozlesmeler?projeId={s.Project}",
                     $"/api/hakedisler?sozlesmeId={s.Contract}"
                 })
        {
            Assert.Equal(1, (await a.GetAsync(url)).GetProperty("totalCount").GetInt32());
            Assert.Equal(0, (await b.GetAsync(url)).GetProperty("totalCount").GetInt32());
        }
    }

    [Fact]
    public async Task B_firmasi_A_firmasinin_kaydini_degistiremez_veya_kullanamaz()
    {
        var a = await platform.RegisterCompanyAsync("A İnşaat");
        var b = await platform.RegisterCompanyAsync("B İnşaat");
        var s = await a.CreateScenarioAsync();
        var own = await b.CreateScenarioAsync();

        async Task NotFound(Task<HttpResponseMessage> request) => Assert.Equal(HttpStatusCode.NotFound, (await request).StatusCode);

        await NotFound(b.Http.PostAsJsonAsync($"/api/sozlesmeler/{s.Contract}/kalemler", new { pozNo = "1", tanim = "x", birim = "m", miktar = 1, birimFiyat = 1 }));
        await NotFound(b.Http.PostAsync($"/api/hakedisler/{s.Payment}/onaya-gonder", null));
        await NotFound(b.Http.PostAsync($"/api/hakedisler/{s.Payment}/onayla", null));
        await NotFound(b.Http.PostAsJsonAsync($"/api/hakedisler/{s.Payment}/kesintiler", new { tur = "Diger", aciklama = "x", tutar = 1 }));
        await NotFound(b.Http.PostAsJsonAsync("/api/hakedisler", new { sozlesmeId = s.Contract, donemBaslangic = "2026-02-01", donemBitis = "2026-02-28" }));
        // Kendi sözleşmesine başka firmanın projesini veya taşeronunu bağlayamaz.
        await NotFound(b.Http.PostAsJsonAsync("/api/sozlesmeler", ApiClient.ContractBody(s.Project, own.Contractor, "X-1")));
        await NotFound(b.Http.PostAsJsonAsync("/api/sozlesmeler", ApiClient.ContractBody(own.Project, s.Contractor, "X-2")));
    }

    [Fact]
    public async Task Ayni_vergi_no_ve_proje_kodu_farkli_firmalarda_kullanilabilir()
    {
        foreach (var company in new[] { await platform.RegisterCompanyAsync("A"), await platform.RegisterCompanyAsync("B") })
        {
            await company.CreateAsync("/api/projects", new { code = "ORTAK", name = "Proje" });
            await company.CreateAsync("/api/taseronlar", new { unvan = "Ortak Taşeron", vergiNo = "3333333333" });
            var repeated = await company.Http.PostAsJsonAsync("/api/projects", new { code = "ortak", name = "Proje" });
            Assert.Contains("KAYIT_ZATEN_VAR", await repeated.Content.ReadAsStringAsync());
        }
    }
}
