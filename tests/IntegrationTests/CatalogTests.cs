using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace IntegrationTests;

[Collection(PlatformCollection.Name)]
public class CatalogTests(PlatformFixture platform)
{
    private static async Task<HttpResponseMessage> ImportAsync(ApiClient client, string name, string validFrom, string rows)
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("Poz No;Tanım;Birim;Birim Fiyat\n" + rows));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        return await client.Http.PostAsync("/api/catalog/books", new MultipartFormDataContent
        {
            { new StringContent(name), "name" }, { new StringContent(validFrom), "validFrom" }, { file, "file", "liste.csv" }
        });
    }

    private static async Task<(string Poz, decimal Price)[]> PricesAsync(ApiClient client, string date) =>
        (await client.GetAsync($"/api/catalog/prices?date={date}")).GetProperty("items").EnumerateArray()
        .Select((JsonElement i) => (i.GetProperty("pozCode").GetString()!, i.GetProperty("unitPrice").GetDecimal())).ToArray();

    [Fact]
    public async Task Fiyat_sorulan_tarihte_gecerli_listeden_gelir()
    {
        var client = await platform.RegisterCompanyAsync("Katalog A.Ş.");
        Assert.True((await ImportAsync(client, "Ocak", "2026-01-01", "15.150.1005;Beton;m3;100\n15.160.1003;Demir;ton;500")).IsSuccessStatusCode);
        Assert.True((await ImportAsync(client, "Temmuz", "2026-07-01", "15.150.1005;Beton;m3;120")).IsSuccessStatusCode);

        Assert.Empty(await PricesAsync(client, "2025-12-31"));
        Assert.Equal([("15.150.1005", 100m), ("15.160.1003", 500m)], await PricesAsync(client, "2026-06-30"));
        Assert.Equal([("15.150.1005", 120m), ("15.160.1003", 500m)], await PricesAsync(client, "2026-07-01"));
    }

    [Fact]
    public async Task Silinen_liste_fiyat_vermez_ve_baska_firma_listeyi_gormez()
    {
        var client = await platform.RegisterCompanyAsync("Katalog A");
        var other = await platform.RegisterCompanyAsync("Katalog B");
        var response = await ImportAsync(client, "Liste", "2026-01-01", "15.150.1005;Beton;m3;100");
        var id = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetGuid();

        Assert.Empty(await PricesAsync(other, "2026-12-01"));
        Assert.Equal(0, (await other.GetAsync("/api/catalog/books")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await other.Http.DeleteAsync($"/api/catalog/books/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.Http.DeleteAsync($"/api/catalog/books/{id}")).StatusCode);
        Assert.Empty(await PricesAsync(client, "2026-12-01"));
        Assert.True((await ImportAsync(client, "Liste", "2026-01-01", "15.150.1005;Beton;m3;90")).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Hatali_dosyadan_hicbir_satir_alinmaz()
    {
        var client = await platform.RegisterCompanyAsync("Katalog C");
        Assert.Equal(HttpStatusCode.BadRequest, (await ImportAsync(client, "Hatalı", "2026-01-01", "15.150.1005;Beton;m3;100\n15.150.1006;Beton;m3;yok")).StatusCode);
        Assert.Equal(0, (await client.GetAsync("/api/catalog/books")).GetArrayLength());
    }
}
