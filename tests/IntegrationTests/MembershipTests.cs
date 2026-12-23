using BuildingBlocks.Application.Security;
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class MembershipTests(PlatformFixture platform)
{
    private static async Task<string> Company(ApiClient c) => (await c.GetAsync("/api/auth/me")).GetProperty("companyName").GetString()!;

    [Fact]
    public async Task Bir_kullanici_iki_firmada_farkli_rolle_calisir()
    {
        var a = await platform.RegisterCompanyAsync("Birinci");
        var b = await platform.RegisterCompanyAsync("İkinci");
        await a.CreateScenarioAsync();
        var email = $"{Guid.NewGuid():N}@test.invalid";

        await platform.InviteAsync(a, Roles.TechnicalOffice, email);
        // İkinci davette hesap zaten var: yanlış parola daveti de tüketmez.
        var invitation = await b.SendAsync(HttpMethod.Post, "/api/members/invitations", new { email, role = Roles.Finance });
        var token = invitation.GetProperty("token").GetString();
        var user = new ApiClient(platform.App.CreateClient());
        var info = await user.SendAsync(HttpMethod.Post, "/api/auth/invitation/inspect", new { token });
        Assert.Equal(("İkinci", true), (info.GetProperty("companyName").GetString(), info.GetProperty("hasAccount").GetBoolean()));
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Http.PostAsJsonAsync("/api/auth/invitation/accept", new { token, password = "yanlis-parola" })).StatusCode);
        await user.PostAsync("/api/auth/invitation/accept", new { token, password = PlatformFixture.TestPassword });
        Assert.Contains("INVITATION_INVALID", await (await user.Http.PostAsJsonAsync("/api/auth/invitation/accept",
            new { token, password = PlatformFixture.TestPassword })).Content.ReadAsStringAsync());

        var me = await user.GetAsync("/api/auth/me");
        Assert.Equal((Roles.Finance, 2), (me.GetProperty("role").GetString(), me.GetProperty("companies").GetArrayLength()));
        Assert.Equal(0, (await user.GetAsync("/api/projects")).GetProperty("totalCount").GetInt32());

        var first = me.GetProperty("companies").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Birinci").GetProperty("id").GetGuid();
        await user.PostAsync("/api/auth/switch-company", new { companyId = first });
        Assert.Equal(Roles.TechnicalOffice, (await user.GetAsync("/api/auth/me")).GetProperty("role").GetString());
        Assert.Equal(1, (await user.GetAsync("/api/projects")).GetProperty("totalCount").GetInt32());

        // Üye olmadığı firmaya geçemez.
        var other = (await (await platform.RegisterCompanyAsync("Üçüncü")).GetAsync("/api/auth/me")).GetProperty("companyId").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await user.Http.PostAsJsonAsync("/api/auth/switch-company", new { companyId = other })).StatusCode);
        Assert.Equal("Birinci", await Company(user));
    }

    [Fact]
    public async Task Cikarilan_kullanici_giremez_son_yonetici_cikarilamaz()
    {
        var admin = await platform.RegisterCompanyAsync("Firma");
        var email = $"{Guid.NewGuid():N}@test.invalid";
        await platform.InviteAsync(admin, Roles.Site, email);
        var members = (await admin.GetAsync("/api/members")).GetProperty("members").EnumerateArray().ToArray();
        Assert.Equal(2, members.Length);
        Guid IdOf(string role) => members.Single(m => m.GetProperty("role").GetString() == role).GetProperty("userId").GetGuid();

        Assert.Contains("LAST_ADMIN", await (await admin.Http.DeleteAsync($"/api/members/{IdOf(Roles.Admin)}")).Content.ReadAsStringAsync());
        Assert.Contains("LAST_ADMIN", await (await admin.Http.PutAsJsonAsync($"/api/members/{IdOf(Roles.Admin)}/role", new { role = Roles.Site })).Content.ReadAsStringAsync());

        (await admin.Http.DeleteAsync($"/api/members/{IdOf(Roles.Site)}")).EnsureSuccessStatusCode();
        var removed = new ApiClient(platform.App.CreateClient());
        await removed.PostAsync("/api/auth/login", new { email, password = PlatformFixture.TestPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, (await removed.Http.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(0, (await removed.GetAsync("/api/projects")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Baska_firmanin_uyelerine_ve_demo_kullanicilarina_dokunulamaz()
    {
        var a = await platform.RegisterCompanyAsync("A");
        var b = await platform.RegisterCompanyAsync("B");
        var userOfA = (await a.GetAsync("/api/auth/me")).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await b.Http.DeleteAsync($"/api/members/{userOfA}")).StatusCode);

        var site = await platform.InviteAsync(a, Roles.Site);
        Assert.Equal(HttpStatusCode.Forbidden, (await site.Http.GetAsync("/api/members")).StatusCode);

        var demo = await platform.LoginDemoAsync(Roles.Admin);
        var response = await demo.Http.PostAsJsonAsync("/api/members/invitations", new { email = "x@test.invalid", role = Roles.Admin });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("DEMO_READ_ONLY", await response.Content.ReadAsStringAsync());
    }
}
