using BuildingBlocks.Domain.SeedWork;
using BuildingBlocks.Infrastructure.Persistence;
using Modules.Catalog.Persistence;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Modules.Projects.Persistence;
using Modules.Takeoff.Persistence;
using Modules.Tender.Persistence;
using NetArchTest.Rules;
using System.Reflection;
using System.Xml.Linq;

namespace ArchitectureTests;

/// <summary>ADR-001 sınırları: bir modül başka bir modüle yalnız onun Contracts projesi üzerinden bağlanır.</summary>
public class ModuleBoundaryTests
{
    private static readonly string Src = FindSrc();
    private static readonly string ModulesDir = Path.Combine(Src, "Modules");

    private static readonly Type[] ModuleContexts =
        [typeof(ProgressPaymentDbContext), typeof(ProjectsDbContext), typeof(CatalogDbContext), typeof(TakeoffDbContext), typeof(TenderDbContext)];

    /// <summary>
    /// Proje dosyaları okunur; kullanılmayan bir referans bile yakalanır (derlenmiş kodda görünmezdi).
    /// </summary>
    [Fact]
    public void Modul_baska_modulun_yalniz_Contracts_projesine_referans_verir()
    {
        var violations = (
            from project in Directory.EnumerateFiles(ModulesDir, "*.csproj", SearchOption.AllDirectories)
            from reference in References(project)
            where reference.StartsWith(ModulesDir)
                  && ModuleOf(reference) != ModuleOf(project)
                  && !reference.EndsWith(".Contracts.csproj")
            select $"{Path.GetFileName(project)} → {Path.GetFileName(reference)}").ToList();

        Assert.True(violations.Count == 0, "Modül sınırı ihlali: " + string.Join(", ", violations));
    }

    [Fact]
    public void Contracts_projeleri_hicbir_modulun_icine_bagli_degildir()
    {
        var contracts = Directory.EnumerateFiles(ModulesDir, "*.Contracts.csproj", SearchOption.AllDirectories).ToList();
        Assert.NotEmpty(contracts);
        Assert.DoesNotContain(contracts.SelectMany(References), r => r.StartsWith(ModulesDir));
    }

    [Fact]
    public void Ortak_katmanlar_modulleri_ve_hostu_bilmez()
    {
        var shared = new[] { "BuildingBlocks", "SharedKernel" }
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(Src, d), "*.csproj", SearchOption.AllDirectories)).ToList();
        Assert.Equal(4, shared.Count);
        Assert.DoesNotContain(shared.SelectMany(References), r => r.StartsWith(ModulesDir) || r.Contains("Host"));
    }

    [Fact]
    public void Hakedis_domaini_altyapiya_bagli_degildir()
    {
        var result = Types.InAssembly(typeof(Modules.ProgressPayment.Domain.Hesaplama.HakedisHesaplayici).Assembly)
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "BuildingBlocks.Infrastructure")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    /// <summary>Yeni bir aggregate eklenip firma bağı unutulursa verisi bütün firmalara açık kalırdı.</summary>
    [Fact]
    public void Her_aggregate_bir_firmaya_aittir()
    {
        var aggregates = ModuleContexts.Append(typeof(Modules.ProgressPayment.Domain.Hesaplama.HakedisHesaplayici))
            .SelectMany(t => t.Assembly.GetTypes())
            .Where(t => t is { IsAbstract: false } && t.IsAssignableTo(typeof(IAggregateRoot)))
            .ToList();
        // Proje, Taşeron, Sözleşme, Hakediş, İş değişikliği, Endeks, Ek dosya, Birim fiyat listesi, Ölçü profili, Model, Revizyon, Eşleme kuralı, Eşleşme kararı,
        // İhale, İhale belgesi, Ödeme takibi, Teminat iadesi
        Assert.Equal(17, aggregates.Count);
        Assert.All(aggregates, t => Assert.True(t.IsAssignableTo(typeof(ITenantEntity)), t.Name));
    }

    [Fact]
    public void Her_modulun_kendi_semasi_vardir()
    {
        var schemas = ModuleContexts.Select(t => (string)t.GetField("SchemaName", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!).ToList();
        Assert.Equal(schemas.Count, schemas.Distinct().Count());
        Assert.All(ModuleContexts, t => Assert.True(t.IsAssignableTo(typeof(ModuleDbContext))));
    }

    private static IEnumerable<string> References(string project) =>
        XDocument.Load(project).Descendants("ProjectReference")
            .Select(r => Path.GetFullPath(Path.Combine(
                Path.GetDirectoryName(project)!, r.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar))));

    private static string ModuleOf(string project) =>
        Path.GetRelativePath(ModulesDir, project).Split(Path.DirectorySeparatorChar)[0];

    private static string FindSrc()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "HakedisTakip.sln")))
                return Path.Combine(dir.FullName, "src");
        throw new DirectoryNotFoundException("HakedisTakip.sln bulunamadı.");
    }
}
