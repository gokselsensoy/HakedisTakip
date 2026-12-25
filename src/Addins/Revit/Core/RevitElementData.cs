namespace Addins.Revit;

/// <summary>
/// Revit elemanından okunan ham bilgi. Ölçüler Revit'in iç birimindedir (feet, ft², ft³); proje birimi ne olursa olsun değişmez.
/// Bu sınıf sayesinde kuralların tamamı Revit açılmadan denenebilir.
/// </summary>
public record RevitElementData
{
    /// <summary>ExportUtils.GetExportId.</summary>
    public required Guid ExportId { get; init; }
    public required long ElementId { get; init; }
    /// <summary>BuiltInCategory adı, ör. "OST_Walls".</summary>
    public required string Category { get; init; }
    /// <summary>Taşıyıcı sistemdeki çapraz elemanı (StructuralType.Brace).</summary>
    public bool IsBrace { get; init; }
    /// <summary>Giydirme cephe (WallKind.Curtain).</summary>
    public bool IsCurtainWall { get; init; }
    /// <summary>Duvar altı sürekli temel (WallFoundation).</summary>
    public bool IsWallFoundation { get; init; }
    public string FamilyName { get; init; } = string.Empty;
    public string TypeName { get; init; } = string.Empty;
    public string? Level { get; init; }
    public double? LevelElevation { get; init; }
    public IReadOnlyList<string> Materials { get; init; } = [];
    /// <summary>Pozun yazıldığı parametre (ör. Assembly Code veya Keynote).</summary>
    public string? ClassificationCode { get; init; }
    /// <summary>"Export to IFC As" parametresi, ör. "IfcFooting" veya "IfcSlab.BASESLAB".</summary>
    public string? IfcExportAs { get; init; }
    /// <summary>HOST_VOLUME_COMPUTED.</summary>
    public double? Volume { get; init; }
    /// <summary>HOST_AREA_COMPUTED.</summary>
    public double? Area { get; init; }
    public double? Length { get; init; }
}
