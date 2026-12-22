using BuildingBlocks.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Testcontainers.PostgreSql;

namespace IntegrationTests;

/// <summary>
/// Gerçek PostgreSQL üzerinde çalışan uygulama. Varsayılan olarak Testcontainers ile geçici bir sunucu açar;
/// TEST_POSTGRES bağlantı metni verilirse o sunucuda bu çalıştırmaya özel bir veritabanı oluşturup sonunda siler.
/// </summary>
public class PlatformFixture : IAsyncLifetime
{
    private readonly string _database = $"hakedis_test_{Guid.NewGuid():N}";
    private PostgreSqlContainer? _container;
    private string _server = null!;

    public WebApplicationFactory<Program> App { get; private set; } = null!;
    public RecordingNotifications Notifications { get; } = new();

    public string ConnectionString(string database) =>
        new NpgsqlConnectionStringBuilder(_server) { Database = database }.ConnectionString;

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable("TEST_POSTGRES") is { Length: > 0 } external)
            _server = external;
        else
        {
            _container = new PostgreSqlBuilder("postgres:16-alpine").Build();
            await _container.StartAsync();
            _server = _container.GetConnectionString();
        }

        await ExecuteAsync("postgres", $"CREATE DATABASE {_database}");
        App = CreateApp(_database);
        _ = App.Server; // migration ve demo verisi açılışta çalışır
    }

    public WebApplicationFactory<Program> CreateApp(string database) => new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
    {
        host.UseEnvironment("Testing");
        host.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString(database));
        host.UseSetting("Database:MigrateOnStartup", "true");
        host.UseSetting("Hangfire:Enabled", "false");
        host.UseSetting("Identity:RegistrationEnabled", "true");
        host.UseSetting("Identity:DemoLoginEnabled", "true");
        host.UseSetting("Identity:AuthRequestsPerMinute", "1000");
        host.UseSetting("Demo:Enabled", "true");
        host.ConfigureTestServices(services => services.AddSingleton<INotificationService>(Notifications));
    });

    public async Task ExecuteAsync(string database, string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(database));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T> ScalarAsync<T>(string database, string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(database));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    public Task<T> ScalarAsync<T>(string sql) => ScalarAsync<T>(_database, sql);

    /// <summary>Yeni bir firma kaydeder; dönen istemci o firmanın yöneticisi olarak oturum açmıştır.</summary>
    public async Task<ApiClient> RegisterCompanyAsync(string name)
    {
        var client = new ApiClient(App.CreateClient());
        await client.PostAsync("/api/auth/register", new
        {
            companyName = name, fullName = "Test Yönetici", email = $"{Guid.NewGuid():N}@test.invalid", password = Guid.NewGuid().ToString()
        });
        return client;
    }

    public async Task<ApiClient> LoginDemoAsync(string role)
    {
        var client = new ApiClient(App.CreateClient());
        await client.PostAsync("/api/auth/demo", new { role });
        return client;
    }

    public async Task DisposeAsync()
    {
        await App.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync("postgres", $"DROP DATABASE IF EXISTS {_database} WITH (FORCE)");
        if (_container is not null) await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public class PlatformCollection : ICollectionFixture<PlatformFixture>
{
    public const string Name = "platform";
}

public class RecordingNotifications : INotificationService
{
    public ConcurrentQueue<(string Target, object Payload)> Sent { get; } = new();

    public Task SendNotificationToUserAsync(string userId, string methodName, object payload) => Record(userId, payload);
    public Task SendNotificationToAllAsync(string methodName, object payload) => Record("*", payload);
    public Task SendNotificationToGroupAsync(string groupName, string methodName, object payload) => Record(groupName, payload);

    private Task Record(string target, object payload)
    {
        Sent.Enqueue((target, payload));
        return Task.CompletedTask;
    }
}

public class ApiClient(HttpClient http)
{
    public HttpClient Http => http;

    public async Task<JsonElement> GetAsync(string url)
    {
        var response = await http.GetAsync(url);
        await EnsureAsync(response);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public async Task PostAsync(string url, object? body = null) => await EnsureAsync(await http.PostAsJsonAsync(url, body ?? new { }));

    public async Task<Guid> CreateAsync(string url, object body)
    {
        var response = await http.PostAsJsonAsync(url, body);
        await EnsureAsync(response);
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task EnsureAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{(int)response.StatusCode} {response.RequestMessage!.RequestUri}: {await response.Content.ReadAsStringAsync()}");
    }

    /// <summary>Proje + taşeron + aktif sözleşme (100 m³ × 1.000 ₺) + bütün miktarı girilmiş taslak hakediş.</summary>
    public async Task<Scenario> CreateScenarioAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var project = await CreateAsync("/api/projects", new { code = $"P-{suffix}", name = "Test projesi" });
        var contractor = await CreateAsync("/api/taseronlar", new { unvan = "Test Taşeron", vergiNo = Random.Shared.NextInt64(1_000_000_000, 9_999_999_999).ToString() });
        var contract = await CreateAsync("/api/sozlesmeler", ContractBody(project, contractor, $"S-{suffix}"));
        await CreateAsync($"/api/sozlesmeler/{contract}/kalemler", new { pozNo = "15.150.1006", tanim = "Beton", birim = "m³", miktar = 100, birimFiyat = 1000 });
        await PostAsync($"/api/sozlesmeler/{contract}/aktiflestir");
        var payment = await CreateAsync("/api/hakedisler", new { sozlesmeId = contract, donemBaslangic = "2026-01-01", donemBitis = "2026-01-31" });
        var item = (await GetAsync($"/api/hakedisler/{payment}")).GetProperty("kalemler")[0].GetProperty("id").GetGuid();
        await EnsureAsync(await http.PutAsJsonAsync($"/api/hakedisler/{payment}/miktarlar", new { kalemler = new[] { new { hakedisKalemiId = item, kumulatifMiktar = 100 } } }));
        return new(project, contractor, contract, payment, item);
    }

    public static object ContractBody(Guid project, Guid contractor, string no) => new
    {
        projeId = project, taseronId = contractor, sozlesmeNo = no, konu = "Test işi", sozlesmeTarihi = "2026-01-01",
        profil = new
        {
            mod = "Ozel", kdvOrani = 0.20, aliciTuru = "BelirlenmisAlici", kdvTevkifatOrani = 0.40, tevkifatKodu = "601",
            tevkifatEsigiKdvDahil = 5_000_000, stopajOrani = 0, damgaVergisiOrani = 0, teminatOrani = 0.05, avansTutari = 0,
            avansMahsupKatsayisi = 1.5, gunlukGecikmeCezasiOrani = 0, gecikmeCezasiTavanOrani = 0
        }
    };
}

public record Scenario(Guid Project, Guid Contractor, Guid Contract, Guid Payment, Guid PaymentItem);
