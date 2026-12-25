using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System.Diagnostics;

namespace Addins.Revit;

/// <summary>
/// Açık modeldeki elemanları okur; kural içermez, kurallar <see cref="ElementConverter"/> içindedir.
/// Revit hacmi ve kesim boyunu her sorguda yeniden hesaplar (eleman başına yaklaşık 5 ms). Okuma bu yüzden adımlara
/// bölünür; adımlar arasında Revit kullanılabilir kalır.
/// </summary>
public sealed class ModelReader
{
    private static readonly TimeSpan StepTime = TimeSpan.FromMilliseconds(250);
    private static int _changes;

    private readonly IReadOnlyList<ElementId> _ids;
    private readonly List<RevitElementData> _elements = [];
    private readonly int _changesAtStart = _changes;
    private int _next;

    /// <summary>Yalnız Revit API bağlamında çağrılır.</summary>
    public ModelReader(Document document)
    {
        (Document, Title) = (document, document.Title);
        var categories = ElementConverter.Categories.Select(Enum.Parse<BuiltInCategory>).ToList();
        using var collector = new FilteredElementCollector(document);
        _ids = collector.WherePasses(new ElementMulticategoryFilter(categories)).WhereElementIsNotElementType()
            .Where(IsInFinalModel).Select(e => e.Id).ToList();
    }

    public Document Document { get; }
    public string Title { get; }
    public IReadOnlyList<RevitElementData> Elements => _elements;
    public bool Done => _next == _ids.Count;
    public int Percent => _ids.Count == 0 ? 100 : _next * 100 / _ids.Count;

    /// <summary>Açık bir belge değişince çağrılır; yarım kalan okuma eski ve yeni ölçüleri karıştırmasın.</summary>
    public static void OnDocumentChanged() => _changes++;

    /// <summary>Bir adımlık elemanı okur. Yalnız Revit API bağlamında çağrılır.</summary>
    public void ReadStep()
    {
        if (!Document.IsValidObject) throw new HakedisApiException("Model okunurken kapatıldı.");
        if (_changes != _changesAtStart) throw new HakedisApiException("Model okunurken değişti. Yeniden karşılaştırın.");
        var clock = Stopwatch.StartNew();
        while (!Done && clock.Elapsed < StepTime) _elements.Add(Read(Document, Document.GetElement(_ids[_next++])));
    }

    /// <summary>Yıkılanlar, seçilmemiş tasarım seçenekleri ve parçaları ayrıca gelen bileşik duvarın kendisi sayılmaz.</summary>
    private static bool IsInFinalModel(Element e) =>
        !e.ViewSpecific && e.DemolishedPhaseId == ElementId.InvalidElementId && e.DesignOption is null or { IsPrimary: true }
        && e is not Wall { IsStackedWall: true };

    private static RevitElementData Read(Document document, Element e)
    {
        var type = document.GetElement(e.GetTypeId()) as ElementType;
        var level = LevelOf(document, e);
        return new()
        {
            ExportId = ExportUtils.GetExportId(document, e.Id),
            ElementId = e.Id.Value,
            Category = e.Category.BuiltInCategory.ToString(),
            IsBrace = e is FamilyInstance { StructuralType: StructuralType.Brace },
            IsCurtainWall = e is Wall { WallType.Kind: WallKind.Curtain },
            IsWallFoundation = e is WallFoundation,
            FamilyName = type?.FamilyName ?? string.Empty,
            TypeName = type?.Name ?? string.Empty,
            Level = level?.Name,
            LevelElevation = level?.Elevation,
            Materials = [.. e.GetMaterialIds(false).Select(id => document.GetElement(id)?.Name).OfType<string>()],
            ClassificationCode = ElementConverter.PozCodeOf(Text(type, BuiltInParameter.KEYNOTE_PARAM), Text(type, BuiltInParameter.ASSEMBLY_CODE)),
            IfcExportAs = ElementConverter.IfcExportAs(
                Flag(e, BuiltInParameter.IFC_EXPORT_ELEMENT), Text(e, BuiltInParameter.IFC_EXPORT_ELEMENT_AS),
                Flag(type, BuiltInParameter.IFC_EXPORT_ELEMENT_TYPE), Text(type, BuiltInParameter.IFC_EXPORT_ELEMENT_TYPE_AS)),
            Volume = Number(e, BuiltInParameter.HOST_VOLUME_COMPUTED),
            Area = Number(e, BuiltInParameter.HOST_AREA_COMPUTED),
            Length = Number(e, BuiltInParameter.STRUCTURAL_FRAME_CUT_LENGTH) ?? Number(e, BuiltInParameter.CURVE_ELEM_LENGTH)
                ?? Number(e, BuiltInParameter.INSTANCE_LENGTH_PARAM)
        };
    }

    /// <summary>Kirişlerde LevelId boştur; kat "Reference Level" parametresindedir.</summary>
    private static Level? LevelOf(Document document, Element e)
    {
        var id = e.LevelId;
        if (id == ElementId.InvalidElementId)
            id = (e.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM) ?? e.get_Parameter(BuiltInParameter.FAMILY_LEVEL_PARAM))?.AsElementId();
        return id is null ? null : document.GetElement(id) as Level;
    }

    private static string? Text(Element? e, BuiltInParameter parameter) => e?.get_Parameter(parameter)?.AsString();

    private static double? Number(Element e, BuiltInParameter parameter) =>
        e.get_Parameter(parameter) is { HasValue: true, StorageType: StorageType.Double } p ? p.AsDouble() : null;

    /// <summary>IFCExportElement ve IFCExportElementType aynı düzendedir: 0 tipe/kategoriye göre, 1 evet, 2 hayır.</summary>
    private static bool? Flag(Element? e, BuiltInParameter parameter) =>
        e?.get_Parameter(parameter) is { HasValue: true, StorageType: StorageType.Integer } p
            ? p.AsInteger() switch { (int)IFCExportElement.Yes => true, (int)IFCExportElement.No => false, _ => null } : null;
}
