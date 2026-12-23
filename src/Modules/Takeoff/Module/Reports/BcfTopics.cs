using Modules.Takeoff.Calculation;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Features;
using System.Globalization;

namespace Modules.Takeoff.Reports;

/// <summary>
/// Tasarımcıya iletilecek konular. Dosya firma dışına gideceği için birim fiyat ve tutar yazılmaz; yalnız miktar farkı yazılır.
/// Aynı tipin aynı sorunu tek konudur; her eleman için ayrı konu gerçek modelde yüzlerce kayıt açardı.
/// </summary>
internal static class BcfTopics
{
    private const int MaxListed = 50;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Modelde düzeltilebilecek sorunlar. Fiyatı olmayan poz veya yanlış birim gibi sorunlar firmanın kendi işidir.</summary>
    private static readonly Dictionary<IssueKind, string> DesignIssues = new()
    {
        [IssueKind.InconsistentQuantity] = "Tutarsız miktar",
        [IssueKind.Deviation] = "Miktar geometriyle uyuşmuyor",
        [IssueKind.OpenGeometry] = "Yüzeyi kapalı değil",
        [IssueKind.LayeredVolume] = "Hacim birden çok malzemeyi içeriyor",
        [IssueKind.MissingQuantity] = "Miktar bulunamadı",
    };

    public static List<BcfTopic> Of(ModelRevision revision, TakeoffResult result)
    {
        var topics = new List<BcfTopic>();
        var byId = result.Elements.ToDictionary(e => e.Element.GlobalId, e => e.Element);
        foreach (var check in revision.Readiness?.Checks.Where(c => c.Passed < c.Applicable) ?? [])
            topics.Add(new($"readiness|{check.Name}", $"Modelde eksik bilgi: {check.Name}", "Metraj hazırlığı",
                $"{check.Description}\n{check.Applicable} elemandan {check.Applicable - check.Passed} tanesi bu koşulu sağlamıyor."
                + (check.Applicable - check.Passed > check.Failed.Count ? $" İlk {check.Failed.Count} tanesi seçilidir." : ""),
                "2E6DA4", revision, check.Failed.Select(id => byId.GetValueOrDefault(id)).OfType<ModelElement>().ToList()));

        foreach (var g in result.Elements.Where(e => e.Layer == MappingLayer.None).GroupBy(e => (e.Element.IfcClass, e.Element.TypeName))
                     .OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            topics.Add(new($"unmapped|{g.Key.IfcClass}|{g.Key.TypeName}", $"Poza bağlanamadı: {Type(g.Key.IfcClass, g.Key.TypeName)} ({g.Count()} eleman)", "Eksik kalem",
                "Bu elemanlar metraja girmedi. Malzemesi, beton sınıfı veya sınıflandırma kodu eksik ya da farklı yazılmış olabilir.\n" + List(g.Select(e => Name(e.Element))),
                "C0392B", revision, g.Select(e => e.Element).ToList()));

        foreach (var g in result.Elements.SelectMany(e => e.Issues.Where(i => DesignIssues.ContainsKey(i.Kind)).Select(i => (e.Element, Issue: i)))
                     .GroupBy(x => (x.Issue.Kind, x.Element.IfcClass, x.Element.TypeName)).OrderBy(g => g.Key))
        {
            var elements = g.Select(x => x.Element).Distinct().ToList();
            topics.Add(new($"issue|{g.Key.Kind}|{g.Key.IfcClass}|{g.Key.TypeName}",
                $"{DesignIssues[g.Key.Kind]}: {Type(g.Key.IfcClass, g.Key.TypeName)} ({elements.Count} eleman)", "Uyarı",
                List(g.Select(x => $"{Name(x.Element)}: {x.Issue.Message}")), "E07B00", revision, elements));
        }
        return topics;
    }

    /// <summary>Silinen elemanlar yeni modelde bulunmadığından o konular eski dosyaya bağlanır. Yalnız komşusu değişen elemanlar yazılmaz.</summary>
    public static List<BcfTopic> Of(RevisionDiff diff)
    {
        var (old, target) = (Lines(diff.BaseTakeoff), Lines(diff.TargetTakeoff));
        return diff.Comparison.Changes.Where(c => c.Kind is ChangeKind.Added or ChangeKind.Deleted or ChangeKind.Changed)
            .GroupBy(c => { var e = (c.Target ?? c.Base)!; return (c.Kind, e.Storey, e.IfcClass, e.TypeName); })
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var (label, color) = g.Key.Kind switch
                {
                    ChangeKind.Added => ("Eklendi", "3B8C1E"),
                    ChangeKind.Deleted => ("Silindi", "C0392B"),
                    _ => ("Değişti", "E07B00")
                };
                var where = g.Key.Storey is null ? "" : $", {g.Key.Storey}";
                return new BcfTopic($"diff|{diff.Base.Id}|{g.Key}", $"{label}: {Type(g.Key.IfcClass, g.Key.TypeName)}{where} ({g.Count()} eleman)", label,
                    $"{diff.Base.Label} → {diff.Target.Label}\n{Quantities(g)}{List(g.Select(Describe))}", color,
                    g.Key.Kind == ChangeKind.Deleted ? diff.Base : diff.Target, g.Select(c => (c.Target ?? c.Base)!).ToList());
            }).ToList();

        string Quantities(IEnumerable<ElementChange> changes)
        {
            var rows = changes.SelectMany(c =>
                    (c.Base is { } b ? old[b.GlobalId].Select(l => (l.PozCode, l.Unit, Quantity: -l.Quantity)) : [])
                    .Concat(c.Target is { } t ? target[t.GlobalId].Select(l => (l.PozCode, l.Unit, l.Quantity)) : []))
                .GroupBy(l => (l.PozCode, l.Unit)).Select(g => (g.Key, Change: g.Sum(l => l.Quantity))).Where(r => r.Change != 0).OrderBy(r => r.Key).ToList();
            return rows.Count == 0 ? "" : "Miktar farkı: " + string.Join("; ", rows.Select(r => $"{r.Key.PozCode} {r.Change.ToString("+#,##0.###;-#,##0.###", Turkish)} {r.Key.Unit}")) + "\n";
        }
    }

    private static Dictionary<string, IReadOnlyList<TakeoffLine>> Lines(TakeoffResult result) => result.Elements.ToDictionary(e => e.Element.GlobalId, e => e.Lines);

    private static string Describe(ElementChange c)
    {
        var name = Name((c.Target ?? c.Base)!);
        if (c.Base is { } b && c.Target is { } t && b.TypeName != t.TypeName) name += $" ({b.TypeName} → {t.TypeName})";
        return c.Differences.Count == 0 ? name : $"{name}: {string.Join(", ", c.Differences)}";
    }

    private static string Type(string ifcClass, string typeName) => typeName.Length == 0 ? $"{ifcClass}, tipsiz" : $"{ifcClass} {typeName}";

    private static string Name(ModelElement e) => e.Name is { Length: > 0 } name ? $"{name} [{e.GlobalId}]" : e.GlobalId;

    private static string List(IEnumerable<string> lines)
    {
        var all = lines.ToList();
        return string.Join("\n", all.Take(MaxListed).Select(l => "- " + l)) + (all.Count > MaxListed ? $"\n… ve {all.Count - MaxListed} eleman daha" : "");
    }
}
