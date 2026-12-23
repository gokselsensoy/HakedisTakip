using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Addins.Revit;

/// <summary>Kullanıcıya gösterilebilecek Türkçe mesaj taşır.</summary>
public class HakedisApiException(string message, HttpStatusCode? status = null, Exception? inner = null) : Exception(message, inner)
{
    public HttpStatusCode? Status => status;
}

/// <summary>
/// HakedisTakip API istemcisi. Oturum çerezi yalnız bellekte durur; parola saklanmaz, Revit kapanınca yeniden giriş gerekir.
/// </summary>
public sealed class HakedisClient(HttpClient http) : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <param name="address">Ör. "https://hakedis.firma.com". Parola açık gitmesin diye http yalnız bu bilgisayar için kabul edilir.</param>
    public static HakedisClient Connect(string address)
    {
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new HakedisApiException("Sunucu adresi geçersiz. Örnek: https://hakedis.firma.com");
        if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback)
            throw new HakedisApiException("Sunucu adresi https ile başlamalı; aksi halde parola ağda açık gider.");
        // Yönlendirme izlenmez: https'ten başka bir adrese sessizce geçilmemeli.
        var handler = new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() };
        return new(new HttpClient(handler) { BaseAddress = new Uri(uri.GetLeftPart(UriPartial.Authority)), Timeout = TimeSpan.FromMinutes(2) });
    }

    public async Task LoginAsync(string email, string password, CancellationToken ct = default)
    {
        using var _ = await SendAsync(HttpMethod.Post, "/api/auth/login", new { email, password }, ct);
    }

    public Task<IReadOnlyList<TenderSummary>> GetTendersAsync(CancellationToken ct = default) =>
        ReadAsync<IReadOnlyList<TenderSummary>>(HttpMethod.Get, "/api/tenders", null, ct);

    public Task<LiveComparison> CompareAsync(
        Guid tenderId, string model, IReadOnlyList<LiveElement> elements, decimal tolerancePercent = 5, CancellationToken ct = default) =>
        ReadAsync<LiveComparison>(HttpMethod.Post, $"/api/tenders/{tenderId}/live-comparison", new { model, elements, tolerancePercent }, ct);

    public void Dispose() => http.Dispose();

    private async Task<T> ReadAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendAsync(method, path, body, ct);
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(Json, ct) ?? throw new JsonException();
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new HakedisApiException("Sunucunun yanıtı anlaşılamadı. Adresin HakedisTakip'e ait olduğunu ve sürümünü kontrol edin.", response.StatusCode, ex);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, options: Json) };
        request.Headers.AcceptLanguage.ParseAdd("tr");
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new HakedisApiException("Sunucuya ulaşılamadı. Adresi ve bağlantınızı kontrol edin.", null, ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new HakedisApiException("Sunucu zamanında yanıt vermedi.", null, ex);
        }
        if (response.IsSuccessStatusCode) return response;
        using (response) throw new HakedisApiException(await MessageAsync(response, ct), response.StatusCode);
    }

    /// <summary>Uygulamanın hata biçimi { message, errors: [{ message }] }; alan hatası varsa genel mesajdan daha açıklayıcıdır.</summary>
    private static async Task<string> MessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = json.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0
                && errors[0].TryGetProperty("message", out var first) && first.GetString() is { Length: > 0 } detail) return detail;
            if (root.TryGetProperty("message", out var message) && message.GetString() is { Length: > 0 } text) return text;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // Yanıt uygulamadan gelmemiş (ör. vekil sunucu sayfası); aşağıdaki genel mesaj kullanılır.
        }
        return $"İstek başarısız oldu (HTTP {(int)response.StatusCode}).";
    }
}
