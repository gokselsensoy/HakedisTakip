using Addins.Revit;
using System.Net;

namespace RevitAddin.UnitTests;

public class HakedisClientTests
{
    [Theory]
    [InlineData("http://hakedis.firma.com")] // parola açık giderdi
    [InlineData("ftp://hakedis.firma.com")]
    [InlineData("hakedis")]
    public void Guvenli_olmayan_adres_reddedilir(string address) =>
        Assert.Throws<HakedisApiException>(() => HakedisClient.Connect(address));

    [Theory]
    [InlineData("https://hakedis.firma.com/ihaleler")]
    [InlineData("http://localhost:5000")]
    public void Https_ve_yerel_adres_kabul_edilir(string address) => HakedisClient.Connect(address).Dispose();

    [Theory]
    [InlineData(400, """{"message":"Genel","errors":[{"field":"Elements","message":"Eleman yok."}]}""", "Eleman yok.")]
    [InlineData(401, """{"message":"E-posta veya parola hatalı.","errors":null}""", "E-posta veya parola hatalı.")]
    [InlineData(400, """{"title":"Bad","errors":{"x":["y"]}}""", "İstek başarısız oldu (HTTP 400).")]
    [InlineData(502, "<html>Bad gateway</html>", "İstek başarısız oldu (HTTP 502).")]
    [InlineData(200, "<html>Başka site</html>", "Sunucunun yanıtı anlaşılamadı")]
    public async Task Hata_kullaniciya_okunur_mesajla_gosterilir(int status, string body, string expected)
    {
        var error = await Assert.ThrowsAsync<HakedisApiException>(() => Client(_ => new((HttpStatusCode)status) { Content = new StringContent(body) }).GetTendersAsync());
        Assert.StartsWith(expected, error.Message);
        Assert.Equal(status, (int)error.Status!);
    }

    [Fact]
    public async Task Ulasilamayan_sunucu_ve_zaman_asimi_ayri_mesaj_verir()
    {
        Assert.StartsWith("Sunucuya ulaşılamadı", (await Assert.ThrowsAsync<HakedisApiException>(() => Client(_ => throw new HttpRequestException()).GetTendersAsync())).Message);
        Assert.StartsWith("Sunucu zamanında", (await Assert.ThrowsAsync<HakedisApiException>(() => Client(_ => throw new TaskCanceledException()).GetTendersAsync())).Message);
        // Kullanıcının iptali hata sayılmaz.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(_ => throw new TaskCanceledException()).GetTendersAsync(new CancellationToken(true)));
    }

    private static HakedisClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new HttpClient(new Handler(respond)) { BaseAddress = new("https://test.invalid") });

    private class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(respond(request));
    }
}
