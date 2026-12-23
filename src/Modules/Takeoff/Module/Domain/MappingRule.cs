using BuildingBlocks.Domain.SeedWork;

namespace Modules.Takeoff.Domain;

/// <summary>Poz miktarının elemanın hangi ölçüsünden alınacağı.</summary>
public enum QuantityBasis
{
    /// <summary>Net hacim (m³).</summary>
    Volume,
    /// <summary>Duvarın boşlukları düşülmüş tek yüz alanı (m²).</summary>
    SideArea,
    /// <summary>Döşemenin plan alanı (m²).</summary>
    PlanArea,
    /// <summary>Kalıp alanı (m²); yalnız geometriden hesaplanır.</summary>
    FormworkArea,
    Length,
    Count,
    /// <summary>Hacim × ölçü profilindeki kg/m³ oranı (ton).</summary>
    RebarWeight
}

/// <summary>
/// Model elemanını poza bağlayan kural. <see cref="TypeName"/> doluysa kullanıcının o tipe verdiği eşlemedir ve genel
/// kuralların önüne geçer. Boş bırakılan koşul aranmaz.
/// </summary>
public class MappingRule : TenantAggregateRoot
{
    public string? IfcClass { get; private set; }
    public string? PredefinedType { get; private set; }
    public string? MaterialContains { get; private set; }
    public string? ConcreteClass { get; private set; }
    public string? TypeName { get; private set; }

    /// <summary>Null: bu tip metraja girmez (ör. mobilya). Yalnız tipe özel eşlemede olabilir.</summary>
    public string? PozCode { get; private set; }
    public QuantityBasis Basis { get; private set; }
    /// <summary>Miktar çarpanı; ör. iki yüzü sıvanan duvarda 2.</summary>
    public decimal Factor { get; private set; }

    private MappingRule() { }

    public static MappingRule Create(MappingRuleData data) => new()
    {
        Id = Guid.NewGuid(), IfcClass = Clean(data.IfcClass), PredefinedType = Clean(data.PredefinedType),
        MaterialContains = Clean(data.MaterialContains), ConcreteClass = Clean(data.ConcreteClass), TypeName = data.TypeName,
        PozCode = Clean(data.PozCode), Basis = data.Basis, Factor = data.Factor
    };

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

public record MappingRuleData(
    string? IfcClass, string? PredefinedType, string? MaterialContains, string? ConcreteClass, string? TypeName,
    string? PozCode, QuantityBasis Basis, decimal Factor = 1);

/// <summary>GlobalId'si değişmiş elemanlar için önerilen eşleşmeye kullanıcının verdiği karar (ADR-006).</summary>
public class MatchDecision : TenantAggregateRoot
{
    public Guid BaseRevisionId { get; private set; }
    public Guid TargetRevisionId { get; private set; }
    public string BaseGlobalId { get; private set; } = null!;
    public string TargetGlobalId { get; private set; } = null!;
    public bool IsSame { get; private set; }

    private MatchDecision() { }

    public static MatchDecision Create(Guid baseRevisionId, Guid targetRevisionId, string baseGlobalId, string targetGlobalId, bool isSame) => new()
    {
        Id = Guid.NewGuid(), BaseRevisionId = baseRevisionId, TargetRevisionId = targetRevisionId,
        BaseGlobalId = baseGlobalId, TargetGlobalId = targetGlobalId, IsSame = isSame
    };
}
