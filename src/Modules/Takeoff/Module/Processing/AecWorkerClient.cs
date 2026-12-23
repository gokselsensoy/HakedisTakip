using Microsoft.Extensions.Configuration;
using Modules.Takeoff.Domain;
using System.Net.Http.Json;

namespace Modules.Takeoff.Processing;

public record WorkerElement(
    string GlobalId, decimal? Volume, decimal SurfaceArea, decimal SideArea, decimal TopArea, decimal BottomArea, decimal? FormworkArea,
    List<decimal> OpeningAreas, List<double> Min, List<double> Max, bool IsClosed)
{
    public ElementGeometry ToGeometry() =>
        new(Volume, SurfaceArea, SideArea, TopArea, BottomArea, FormworkArea, OpeningAreas, Min, Max, IsClosed);
}

public record WorkerAnalysis(string Schema, List<WorkerElement> Elements, ReadinessReport Readiness);

public interface IGeometryAnalyzer
{
    /// <returns>Servis adresi ayarlanmamışsa null; metraj yalnız modeldeki miktarlardan çıkarılır.</returns>
    Task<WorkerAnalysis?> AnalyzeAsync(Stream ifc, CancellationToken cancellationToken);
}

/// <summary>Geometri hesabını Python servisine (workers/aec-worker) yaptırır.</summary>
internal class AecWorkerClient(HttpClient http, IConfiguration configuration) : IGeometryAnalyzer
{
    private readonly string? _url = configuration["AecWorker:Url"];

    public async Task<WorkerAnalysis?> AnalyzeAsync(Stream ifc, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_url)) return null;
        using var response = await http.PostAsync($"{_url.TrimEnd('/')}/analyze", new StreamContent(ifc), cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<WorkerAnalysis>(cancellationToken)
            ?? throw new InvalidOperationException("Geometri servisi boş yanıt döndü.");
    }
}
