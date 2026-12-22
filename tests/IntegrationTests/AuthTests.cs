using BuildingBlocks.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class AuthTests(PlatformFixture platform)
{
    [Fact]
    public void Oturumsuz_erisilebilen_adresler_yalniz_bunlardir()
    {
        var anonymous = platform.App.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText!.Trim('/'))
            .Distinct().Order().ToArray();

        Assert.Equal(new[]
        {
            "api/auth/demo", "api/auth/login", "api/auth/options", "api/auth/register", "api/{**path}", "health", "{*path:nonfile}"
        }.Order(), anonymous);
    }

    [Theory]
    [InlineData("/api/projects")]
    [InlineData("/api/hakedisler?sozlesmeId=00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/catalog/prices")]
    [InlineData("/api/auth/me")]
    public async Task Oturumsuz_istek_401_alir(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await platform.App.CreateClient().GetAsync(url)).StatusCode);

    [Theory]
    [InlineData(Roles.Site, HttpStatusCode.Forbidden)]
    [InlineData(Roles.TechnicalOffice, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Finance, HttpStatusCode.Forbidden)]
    [InlineData(Roles.ProjectManager, HttpStatusCode.NotFound)] // yetkisi var, kayıt yok
    [InlineData(Roles.Admin, HttpStatusCode.NotFound)]
    public async Task Hakedisi_yalniz_proje_muduru_ve_yonetici_onaylar(string role, HttpStatusCode expected)
    {
        var client = await platform.LoginDemoAsync(role);
        Assert.Equal(expected, (await client.Http.PostAsync($"/api/hakedisler/{Guid.NewGuid()}/onayla", null)).StatusCode);
    }

    [Fact]
    public async Task Parola_dogruysa_girilir_yanlissa_401_cikista_oturum_biter()
    {
        var email = $"{Guid.NewGuid():N}@test.invalid";
        var password = Guid.NewGuid().ToString();
        var client = platform.App.CreateClient();
        var kayit = await client.PostAsJsonAsync("/api/auth/register", new { companyName = "C", fullName = "D", email, password });
        Assert.Equal(HttpStatusCode.NoContent, kayit.StatusCode);
        await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { email, password = "yanlis" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/login", new { email, password })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Kisa_parolayla_kayit_firma_da_olusturmaz()
    {
        var name = $"Kısa {Guid.NewGuid():N}";
        var response = await platform.App.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { companyName = name, fullName = "D", email = $"{Guid.NewGuid():N}@test.invalid", password = "kisa" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("en az 10 karakter", System.Text.RegularExpressions.Regex.Unescape(await response.Content.ReadAsStringAsync()));
        Assert.Equal(0L, await platform.ScalarAsync<long>($"SELECT count(*) FROM identity.\"Tenants\" WHERE \"Name\" = '{name}'"));
    }
}
