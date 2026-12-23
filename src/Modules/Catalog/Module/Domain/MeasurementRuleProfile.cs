using BuildingBlocks.Domain.SeedWork;
using Modules.Catalog.Contracts;

namespace Modules.Catalog.Domain;

/// <summary>
/// Firmanın ölçü kuralları; firma başına tek kayıt. Boşluk düşme ve kalıp temas kurallarının resmi metni bulunamadığı için
/// varsayılan profil "doğrulanmamış" başlar.
/// </summary>
public class MeasurementRuleProfile : TenantAggregateRoot
{
    public const int NameMaxLength = 200;
    public const int SourceMaxLength = 500;

    public static readonly MeasurementRules Default = new(
        "Varsayılan ölçü kuralları", "Resmi metinle doğrulanmadı; donatı oranları yalnız örnektir.", IsVerified: false,
        WallOpeningThreshold: 0, DeductFormworkContact: true, DeviationTolerancePercent: 2,
        new RebarRatios(Footing: 80, Column: 140, Beam: 130, Slab: 90, Wall: 100, Other: 100));

    public string Name { get; private set; } = null!;
    public string? Source { get; private set; }
    public bool IsVerified { get; private set; }
    public decimal WallOpeningThreshold { get; private set; }
    public bool DeductFormworkContact { get; private set; }
    public decimal DeviationTolerancePercent { get; private set; }
    public decimal RebarFooting { get; private set; }
    public decimal RebarColumn { get; private set; }
    public decimal RebarBeam { get; private set; }
    public decimal RebarSlab { get; private set; }
    public decimal RebarWall { get; private set; }
    public decimal RebarOther { get; private set; }

    private MeasurementRuleProfile() { }

    public static MeasurementRuleProfile Create(MeasurementRules rules)
    {
        var profile = new MeasurementRuleProfile { Id = Guid.NewGuid() };
        profile.Update(rules);
        return profile;
    }

    public void Update(MeasurementRules rules)
    {
        Name = rules.Name.Trim();
        Source = string.IsNullOrWhiteSpace(rules.Source) ? null : rules.Source.Trim();
        (IsVerified, WallOpeningThreshold, DeductFormworkContact, DeviationTolerancePercent) =
            (rules.IsVerified, rules.WallOpeningThreshold, rules.DeductFormworkContact, rules.DeviationTolerancePercent);
        (RebarFooting, RebarColumn, RebarBeam, RebarSlab, RebarWall, RebarOther) = rules.Rebar;
    }

    public MeasurementRules ToRules() => new(Name, Source, IsVerified, WallOpeningThreshold, DeductFormworkContact, DeviationTolerancePercent,
        new RebarRatios(RebarFooting, RebarColumn, RebarBeam, RebarSlab, RebarWall, RebarOther));
}
