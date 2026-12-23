using Modules.Takeoff.Domain;

namespace Modules.Takeoff.Calculation;

public enum ChangeKind
{
    Added, Deleted, Changed,
    /// <summary>Elemanın kendisi aynı; komşusu değiştiği için kalıp alanı farklı.</summary>
    Affected,
    Unchanged
}

public record ElementChange(ChangeKind Kind, ModelElement? Base, ModelElement? Target, IReadOnlyList<string> Differences, bool MatchedByUser = false);

/// <summary>GlobalId'si değişmiş ama yeri ve türü aynı görünen iki eleman. Kullanıcı onaylayana kadar silinen + eklenen sayılır.</summary>
public record MatchCandidate(ModelElement Base, ModelElement Target, double Overlap);

public record RevisionComparison(IReadOnlyList<ElementChange> Changes, IReadOnlyList<MatchCandidate> Candidates);

/// <summary>İki revizyonun elemanlarını önce GlobalId ile, kalanları kullanıcının onayladığı eşleşmelerle karşılaştırır (ADR-006).</summary>
public static class RevisionComparer
{
    /// <summary>Kutuların kesişim / birleşim oranı; altındaki çiftler önerilmez.</summary>
    public const double MinOverlap = 0.5;
    private const double LengthTolerance = 0.001; // 1 mm
    private const decimal RelativeTolerance = 0.0001m;

    public static RevisionComparison Compare(
        IReadOnlyCollection<ModelElement> baseElements, IReadOnlyCollection<ModelElement> targetElements, IEnumerable<MatchDecision> decisions)
    {
        var targets = targetElements.ToDictionary(e => e.GlobalId);
        var changes = new List<ElementChange>();
        var deleted = new Dictionary<string, ModelElement>();
        foreach (var old in baseElements)
        {
            if (targets.Remove(old.GlobalId, out var same)) changes.Add(Compare(old, same, matchedByUser: false));
            else deleted.Add(old.GlobalId, old);
        }

        var rejected = new HashSet<(string, string)>();
        foreach (var decision in decisions)
        {
            if (!decision.IsSame) rejected.Add((decision.BaseGlobalId, decision.TargetGlobalId));
            else if (deleted.TryGetValue(decision.BaseGlobalId, out var old) && targets.TryGetValue(decision.TargetGlobalId, out var target))
            {
                deleted.Remove(old.GlobalId);
                targets.Remove(target.GlobalId);
                changes.Add(Compare(old, target, matchedByUser: true));
            }
        }

        changes.AddRange(deleted.Values.Select(e => new ElementChange(ChangeKind.Deleted, e, null, [])));
        changes.AddRange(targets.Values.Select(e => new ElementChange(ChangeKind.Added, null, e, [])));
        return new(changes, FindCandidates(deleted.Values, targets.Values, rejected));
    }

    private static ElementChange Compare(ModelElement old, ModelElement target, bool matchedByUser)
    {
        var differences = new List<string>();
        void Check(bool same, string name) { if (!same) differences.Add(name); }

        Check(old.IfcClass == target.IfcClass && old.PredefinedType == target.PredefinedType, "Sınıf");
        Check(old.Name == target.Name, "Ad");
        Check(old.TypeName == target.TypeName, "Tip");
        Check(old.Storey == target.Storey, "Kat");
        Check(old.Materials == target.Materials && old.ConcreteClass == target.ConcreteClass, "Malzeme");
        Check(SameQuantities(old.Quantities, target.Quantities), "Miktar");
        if (old.Geometry is { } a && target.Geometry is { } b)
        {
            Check(SameGeometry(a, b), "Geometri");
            if (differences.Count == 0 && !Same(a.FormworkArea ?? 0, b.FormworkArea ?? 0))
                return new(ChangeKind.Affected, old, target, ["Kalıp (komşu eleman)"], matchedByUser);
        }
        return new(differences.Count > 0 ? ChangeKind.Changed : ChangeKind.Unchanged, old, target, differences, matchedByUser);
    }

    private static bool SameQuantities(IReadOnlyDictionary<string, decimal> a, IReadOnlyDictionary<string, decimal> b) =>
        a.Count == b.Count && a.All(q => b.TryGetValue(q.Key, out var value) && Same(q.Value, value));

    private static bool SameGeometry(ElementGeometry a, ElementGeometry b) =>
        Same(a.Volume ?? 0, b.Volume ?? 0) && Same(a.SurfaceArea, b.SurfaceArea) &&
        a.Min.Zip(b.Min).Concat(a.Max.Zip(b.Max)).All(p => Math.Abs(p.First - p.Second) <= LengthTolerance);

    private static bool Same(decimal a, decimal b) => Math.Abs(a - b) <= Math.Max(0.00001m, RelativeTolerance * Math.Max(Math.Abs(a), Math.Abs(b)));

    private static List<MatchCandidate> FindCandidates(
        IEnumerable<ModelElement> deleted, IEnumerable<ModelElement> added, HashSet<(string, string)> rejected)
    {
        var addedByPlace = added.ToLookup(e => (e.IfcClass, e.Storey));
        var pairs = from old in deleted
                    from target in addedByPlace[(old.IfcClass, old.Storey)]
                    where !rejected.Contains((old.GlobalId, target.GlobalId))
                    let overlap = Overlap(old.Geometry, target.Geometry)
                    where overlap >= MinOverlap
                    orderby overlap descending, old.GlobalId, target.GlobalId
                    select new MatchCandidate(old, target, Math.Round(overlap, 3));

        var used = new HashSet<string>(); // bir eleman yalnız en iyi çiftinde önerilir
        return pairs.ToList().Where(p => !used.Contains(p.Base.GlobalId) && !used.Contains(p.Target.GlobalId) && used.Add(p.Base.GlobalId) && used.Add(p.Target.GlobalId)).ToList();
    }

    internal static double Overlap(ElementGeometry? a, ElementGeometry? b)
    {
        if (a is null || b is null) return 0;
        double intersection = 1, volumeA = 1, volumeB = 1;
        for (var i = 0; i < 3; i++)
        {
            // Çok ince elemanda (levha) sıfıra bölmemek için en az 1 mm kalınlık.
            var (lengthA, lengthB) = (Math.Max(a.Max[i] - a.Min[i], LengthTolerance), Math.Max(b.Max[i] - b.Min[i], LengthTolerance));
            var start = Math.Max(a.Min[i], b.Min[i]);
            intersection *= Math.Max(0, Math.Min(a.Min[i] + lengthA, b.Min[i] + lengthB) - start);
            volumeA *= lengthA;
            volumeB *= lengthB;
        }
        return intersection / (volumeA + volumeB - intersection);
    }
}
