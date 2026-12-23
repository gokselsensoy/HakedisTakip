using BuildingBlocks.Domain.SeedWork;

namespace Modules.Takeoff.Domain;

/// <summary>
/// Modelden okunan yapı elemanı. Yazıldıktan sonra değişmez. TenantId taşımaz; her zaman firmaya ait revizyon üzerinden okunur.
/// Bütün ölçüler metre, m² ve m³'e çevrilmiştir.
/// </summary>
public class ModelElement : Entity
{
    public const int TextMaxLength = 500;

    public Guid RevisionId { get; private set; }
    public required string GlobalId { get; init; }
    /// <summary>"IfcWall" gibi. Eski "StandardCase" türleri ana türüne indirgenir.</summary>
    public required string IfcClass { get; init; }
    public string? PredefinedType { get; init; }
    public string? Name { get; init; }
    /// <summary>Modeldeki tip adı; tipsiz elemanda boş metin.</summary>
    public string TypeName { get; init; } = string.Empty;
    public string? Storey { get; init; }
    public decimal? StoreyElevation { get; init; }
    /// <summary>Malzeme adında virgül geçebildiği için adlar bununla ayrılır.</summary>
    public const string MaterialSeparator = "; ";
    public string? Materials { get; init; }
    /// <summary>"C30/37" gibi.</summary>
    public string? ConcreteClass { get; init; }
    public string? ClassificationCode { get; init; }
    public IReadOnlyDictionary<string, decimal> Quantities { get; init; } = new Dictionary<string, decimal>();
    public ElementGeometry? Geometry { get; private set; }

    public string DisplayName => Name is { Length: > 0 } ? Name : GlobalId;

    public ModelElement() => Id = Guid.NewGuid();

    internal void Attach(Guid revisionId, ElementGeometry? geometry) => (RevisionId, Geometry) = (revisionId, geometry);
}

/// <param name="Volume">Yüzeyi kapalı olmayan elemanda null: hacim anlamsız çıkardı.</param>
/// <param name="SideArea">Elemanın en geniş düşey yüzünün boşluklar düşülmüş alanı (duvarda tek yüz).</param>
/// <param name="FormworkArea">Yan ve alt yüzlerden başka betonarme elemana değen kısımlar düşülerek; betonarme değilse null.</param>
public record ElementGeometry(
    decimal? Volume, decimal SurfaceArea, decimal SideArea, decimal TopArea, decimal BottomArea, decimal? FormworkArea,
    IReadOnlyList<decimal> OpeningAreas, IReadOnlyList<double> Min, IReadOnlyList<double> Max, bool IsClosed);
