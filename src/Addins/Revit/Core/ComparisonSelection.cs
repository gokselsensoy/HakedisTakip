namespace Addins.Revit;

/// <summary>Karşılaştırma sonucundan Revit'te seçilecek elemanları bulur.</summary>
public class ComparisonSelection(LiveComparison result, IReadOnlyDictionary<string, long> elementIds)
{
    private readonly ILookup<string, long> _byPoz = result.Elements.Where(e => elementIds.ContainsKey(e.GlobalId))
        .SelectMany(e => e.PozCodes.Select(p => (Poz: p, Id: elementIds[e.GlobalId]))).ToLookup(x => x.Poz, x => x.Id);

    /// <summary>Satırdaki poza bağlı elemanlar; yalnız cetvelde olan pozda boş.</summary>
    public IReadOnlyList<long> ElementsOf(ComparisonRow row) => _byPoz[row.Label].ToList();

    /// <summary>Hiçbir poza bağlanmamış elemanlar.</summary>
    public IReadOnlyList<long> Unmapped { get; } =
        result.Elements.Where(e => e.IsUnmapped && elementIds.ContainsKey(e.GlobalId)).Select(e => elementIds[e.GlobalId]).ToList();
}
