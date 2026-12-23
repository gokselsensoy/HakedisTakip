using Modules.Takeoff.Processing;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace WebApi.Demo
{
    /// <summary>
    /// Demo modellerinin geometri sonucu aec-worker ile önceden hesaplanıp depoya konmuştur; böylece demo, geometri servisi
    /// kurulu olmadan da tam çalışır. Başka dosyalar asıl servise gider.
    /// </summary>
    internal class DemoGeometry(IGeometryAnalyzer inner) : IGeometryAnalyzer
    {
        private static readonly Lazy<Dictionary<string, string>> AnalysisByHash = new(() =>
            new[] { "bina_revA", "bina_revB" }.ToDictionary(n => Hash(Open($"{n}.ifc")), n => $"{n}.analysis.json"));

        public static void Decorate(IServiceCollection services)
        {
            var original = services.Last(s => s.ServiceType == typeof(IGeometryAnalyzer));
            services.Remove(original);
            services.AddTransient<IGeometryAnalyzer>(provider => new DemoGeometry((IGeometryAnalyzer)original.ImplementationFactory!(provider)));
        }

        public async Task<WorkerAnalysis?> AnalyzeAsync(Stream ifc, CancellationToken cancellationToken)
        {
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(ifc, cancellationToken));
            ifc.Position = 0;
            if (!AnalysisByHash.Value.TryGetValue(hash, out var analysis)) return await inner.AnalyzeAsync(ifc, cancellationToken);
            await using var recorded = Open(analysis);
            return await JsonSerializer.DeserializeAsync<WorkerAnalysis>(recorded, JsonSerializerOptions.Web, cancellationToken);
        }

        private static string Hash(Stream stream)
        {
            using (stream) return Convert.ToHexString(SHA256.HashData(stream));
        }

        private static Stream Open(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
    }
}
