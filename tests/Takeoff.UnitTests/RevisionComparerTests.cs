using Modules.Takeoff.Calculation;
using Modules.Takeoff.Domain;
using System.Text.Json;
using static Takeoff.UnitTests.Sample;

namespace Takeoff.UnitTests;

public class RevisionComparerTests
{
    private static readonly RevisionComparison Diff = RevisionComparer.Compare(RevA.Value, RevB.Value, []);

    private static string[] Ids(ChangeKind kind) =>
        Diff.Changes.Where(c => c.Kind == kind).Select(c => (c.Target ?? c.Base)!.GlobalId).Order(StringComparer.Ordinal).ToArray();

    /// <summary>Bağımsız bir programın (IfcOpenShell ifcdiff) bulduğu eleman kümeleriyle birebir aynı olmalı.</summary>
    [Fact]
    public void Eklenen_silinen_ve_degisenler_ifcdiff_ile_ayni()
    {
        using var file = Open("ifcdiff_A_B.json");
        var oracle = JsonSerializer.Deserialize<Dictionary<string, string[]>>(file)!;
        Assert.Equal(oracle["added"].Order(StringComparer.Ordinal), Ids(ChangeKind.Added));
        Assert.Equal(oracle["deleted"].Order(StringComparer.Ordinal), Ids(ChangeKind.Deleted));
        Assert.Equal(oracle["changed"].Order(StringComparer.Ordinal), Ids(ChangeKind.Changed));
    }

    [Fact]
    public void Kimligi_degisen_kiris_onerilir_onaylaninca_degismemis_sayilir()
    {
        var candidate = Assert.Single(Diff.Candidates);
        Assert.Equal(("K-2-1", "K-2-1", 1.0), (candidate.Base.Name, candidate.Target.Name, candidate.Overlap));

        RevisionComparison Decide(bool same) => RevisionComparer.Compare(RevA.Value, RevB.Value,
            [MatchDecision.Create(Guid.NewGuid(), Guid.NewGuid(), candidate.Base.GlobalId, candidate.Target.GlobalId, same)]);

        var accepted = Decide(true);
        Assert.Empty(accepted.Candidates);
        Assert.Equal(ChangeKind.Unchanged, accepted.Changes.Single(c => c.MatchedByUser).Kind);
        Assert.Equal(["P-1-1"], accepted.Changes.Where(c => c.Kind == ChangeKind.Added).Select(c => c.Target!.Name));

        var rejected = Decide(false);
        Assert.Empty(rejected.Candidates);
        Assert.Equal(2, rejected.Changes.Count(c => c.Kind == ChangeKind.Deleted));
    }

    [Fact]
    public void Bir_eleman_yalniz_en_cok_ortusen_cifte_onerilir()
    {
        ModelElement At(string id, double x) => Element(id, geometry: Box(x, 0, 0, 1, 1, 1));
        var candidates = RevisionComparer.Compare([At("eski", 0)], [At("yakin", 0.1), At("uzak", 0.3), At("baska-yer", 5)], []).Candidates;
        Assert.Equal(["yakin"], candidates.Select(c => c.Target.GlobalId));
    }

    /// <summary>
    /// Rev A → B'de farkı olan elemanların tutar etkisi, çizim ölçülerinden bağımsız formülle hesaplanıp karşılaştırılır
    /// (README'deki tablo). Fiyat: beton 3.200, kalıp 560, donatı 33.800 ₺/ton, tuğla duvar 610.
    /// </summary>
    [Fact]
    public void Eleman_bazinda_tutar_farki_elle_hesapla_ayni()
    {
        static decimal R(decimal v) => Math.Round(v, 3, MidpointRounding.AwayFromZero);
        static decimal Money(decimal quantity, decimal price) => Math.Round(R(quantity) * price, 2, MidpointRounding.AwayFromZero);
        static decimal Concrete(decimal volume, decimal formwork, decimal kgPerM3) =>
            Money(volume, 3200) + Money(formwork, 560) + Money(volume * kgPerM3 / 1000, 33800);
        const decimal beam = 0.25m * 0.35m, u = 0.25m + 2 * 0.35m; // kiriş kesiti ve kalıp çevresi (alt + iki yan)

        decimal Column(decimal a) => Concrete(a * a * 2.85m, 4 * a * 2.85m - 4 * beam, 140);
        decimal Beam(decimal length) => Concrete(length * beam, length * u, 130);
        // 15,40×9,40 döşemenin altı + kenarı, altındaki kiriş (toplam boy l) ve kolon üstleri düşülür
        decimal Slab(decimal l, decimal columns) => Concrete(21.714m, 15.4m * 9.4m + 2 * 24.8m * 0.15m - l * 0.25m - columns, 90);

        var expected = new Dictionary<string, decimal>
        {
            ["S-Z-6"] = Column(0.6m) - Column(0.4m),
            ["K-Z-4"] = Beam(4.5m) - Beam(4.6m),
            ["K-Z-5"] = Beam(4.5m) - Beam(4.6m),
            ["K-Z-12"] = Beam(4.0m) - Beam(4.1m),
            ["K-Z-13"] = Beam(4.0m) - Beam(4.1m),
            ["DS-Z"] = Slab(73.8m, 11 * 0.16m + 0.36m) - Slab(74.2m, 12 * 0.16m),
            ["D-Z-3"] = -Money(4.6m * 2.5m, 610),
            ["D-1-1"] = Money(4.6m * 2.5m - 1.8m, 610) - Money(4.6m * 2.5m, 610),
            ["K-2-1"] = 0, // silinip aynı yere yeniden çizildi: eksi ve artı birbirini götürür
            ["P-1-1"] = 0, // pencereye poz bağlanmadı, eksik listesinde görünür
        };

        var calculator = new TakeoffCalculator(Rules, Measurement, Prices);
        decimal Amount(ElementTakeoff e) => e.Lines.Sum(l => TakeoffCalculator.Amount(l.Quantity, Prices[l.PozCode].UnitPrice)!.Value);
        var old = calculator.Calculate(RevA.Value).Elements.ToLookup(e => e.Element.Name!, Amount);
        var target = calculator.Calculate(RevB.Value).Elements.ToLookup(e => e.Element.Name!, Amount);
        var actual = Diff.Changes.Where(c => c.Kind != ChangeKind.Unchanged).Select(c => (c.Target ?? c.Base)!.Name!).Distinct()
            .ToDictionary(n => n, n => target[n].Sum() - old[n].Sum());

        Assert.Equal(expected.OrderBy(e => e.Key), actual.OrderBy(e => e.Key));
    }
}
