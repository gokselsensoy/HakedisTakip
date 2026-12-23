using Modules.Takeoff.Calculation;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Features;
using Modules.Takeoff.Reports;
using System.IO.Compression;
using System.Xml.Linq;
using static Takeoff.UnitTests.Sample;

namespace Takeoff.UnitTests;

public class BcfTests
{
    private static readonly ModelRevision Revision = Ready("Rev A");

    [Fact]
    public void Ornek_binada_yalniz_pencereler_bildirilir()
    {
        var topic = Assert.Single(BcfTopics.Of(Revision, new TakeoffCalculator(Rules, Measurement, Prices).Calculate(RevA.Value)), t => t.Label == "Eksik kalem");
        Assert.StartsWith("Poza bağlanamadı: IfcWindow", topic.Title);
        Assert.All(topic.Elements, e => Assert.Equal("IfcWindow", e.IfcClass));
        Assert.All(topic.Elements, e => Assert.Contains(e.GlobalId, topic.Description));
    }

    [Fact]
    public void Tasarimcinin_duzeltebilecegi_uyari_yazilir_fiyat_eksigi_yazilmaz()
    {
        var elements = new[] { Element("Fiyatsiz", quantities: ("NetVolume", 1m)), Element("Farkli", geometry: Box(0, 0, 0, 1, 1, 1), quantities: ("NetVolume", 2m)) };
        var result = new TakeoffCalculator([Rule("15.999.9999", QuantityBasis.Volume)], Measurement, Prices).Calculate(elements);
        Assert.Contains(result.Elements[0].Issues, i => i.Kind == IssueKind.MissingPrice);
        var topic = Assert.Single(BcfTopics.Of(Revision, result));
        Assert.Equal(("Uyarı", "Farkli"), (topic.Label, Assert.Single(topic.Elements).GlobalId));
    }

    [Fact]
    public void Revizyon_farki_gruplanir_silinen_eski_dosyaya_baglanir_tutar_yazilmaz()
    {
        var topics = BcfTopics.Of(Diff());
        Assert.Equal(["Değişti", "Eklendi", "Silindi"], topics.Select(t => t.Label).Distinct().Order(StringComparer.Ordinal));
        Assert.All(topics, t => Assert.Equal(t.Label == "Silindi" ? "Rev A" : "Rev B", t.Model.Label));
        // 40×40 kolon 60×60 oldu: 2,85 × (0,36 − 0,16) = 0,570 m³
        Assert.Contains(topics, t => t.Label == "Değişti" && t.Description.Contains("15.150.1006 +0,57 m³"));
        Assert.All(topics, t => Assert.DoesNotContain("TL", t.Description));
        Assert.All(topics, t => Assert.DoesNotContain("₺", t.Description));
    }

    /// <summary>Sıra, BCF 2.1 şemasındaki xs:sequence'tır; program sırası bozuk dosyayı açmayabilir.</summary>
    [Fact]
    public void Dosya_bcf_2_1_duzenindedir()
    {
        using var zip = Open(BcfFile.Create("Ayşe Yılmaz", BcfTopics.Of(Diff())));
        Assert.Equal("2.1", Xml(zip, "bcf.version").Attribute("VersionId")!.Value);
        var markups = zip.Entries.Where(e => e.Name == "markup.bcf").ToList();
        Assert.NotEmpty(markups);
        foreach (var entry in markups)
        {
            var folder = entry.FullName.Split('/')[0];
            var markup = Xml(zip, entry.FullName);
            Assert.Equal(["Header", "Topic", "Viewpoints"], Names(markup));
            var topic = markup.Element("Topic")!;
            Assert.Equal(folder, topic.Attribute("Guid")!.Value);
            Assert.Equal(["Title", "Index", "Labels", "CreationDate", "CreationAuthor", "Description"], Names(topic));

            var view = Xml(zip, $"{folder}/{markup.Element("Viewpoints")!.Element("Viewpoint")!.Value}");
            Assert.Equal(markup.Element("Viewpoints")!.Attribute("Guid")!.Value, view.Attribute("Guid")!.Value);
            Assert.Equal(["Components", "PerspectiveCamera"], Names(view));
            Assert.Equal(["Selection", "Visibility", "Coloring"], Names(view.Element("Components")!));
            Assert.All(view.Descendants("Component"), c => Assert.Equal(22, c.Attribute("IfcGuid")!.Value.Length));
            Assert.Matches("^[0-9A-F]{6}$", view.Descendants("Color").Single().Attribute("Color")!.Value);
            Assert.Equal(["CameraViewPoint", "CameraDirection", "CameraUpVector", "FieldOfView"], Names(view.Element("PerspectiveCamera")!));
        }
    }

    [Fact]
    public void Kamera_elemana_bakar_ve_yukari_yonu_diktir()
    {
        const string id = "0123456789ABCDEFGHIJKL";
        using var zip = Open(BcfFile.Create("A", [Topic(Element(id, geometry: Box(10, 20, 0, 2, 2, 2)))]));
        var camera = Xml(zip, zip.Entries.Single(e => e.Name == "viewpoint.bcfv").FullName).Element("PerspectiveCamera")!;
        var (eye, direction, up) = (Vector("CameraViewPoint"), Vector("CameraDirection"), Vector("CameraUpVector"));
        Assert.Equal(1, Dot(direction, direction), 4);
        Assert.Equal(1, Dot(up, up), 4);
        Assert.Equal(0, Dot(direction, up), 4);
        Assert.True(up[2] > 0 && eye[2] > 2);
        double[] toCenter = [11 - eye[0], 21 - eye[1], 1 - eye[2]];
        Assert.Equal(Math.Sqrt(Dot(toCenter, toCenter)), Dot(toCenter, direction), 3); // merkez tam bakış doğrultusunda

        double[] Vector(string name) => camera.Element(name)!.Elements().Select(e => (double)e).ToArray();
        static double Dot(double[] a, double[] b) => a.Zip(b, (x, y) => x * y).Sum();
    }

    [Fact]
    public void Yeniden_uretilen_konu_ayni_kimligi_alir_gecersiz_kimlik_ve_karakter_atlanir()
    {
        var topic = Topic(Element("kisa")) with { Title = "Duvar\u0001 <A&B>", Elements = [Element("kisa"), Element("0123456789ABCDEFGHIJKL")] };
        string[] Ids() { using var zip = Open(BcfFile.Create("A", [topic])); return zip.Entries.Select(e => e.FullName).ToArray(); }
        Assert.Equal(Ids(), Ids());

        using var file = Open(BcfFile.Create("A", [topic]));
        Assert.Equal("Duvar <A&B>", Xml(file, file.Entries.Single(e => e.Name == "markup.bcf").FullName).Element("Topic")!.Element("Title")!.Value);
        Assert.Single(Xml(file, file.Entries.Single(e => e.Name == "viewpoint.bcfv").FullName).Descendants("Selection").Elements());

        // Seçilebilecek eleman yoksa görünüm noktası da yoktur; geometri yoksa yalnız kamera eksiktir.
        using var empty = Open(BcfFile.Create("A", [Topic(Element("kisa"))]));
        Assert.DoesNotContain(empty.Entries, e => e.Name == "viewpoint.bcfv");
        Assert.Null(Xml(file, file.Entries.Single(e => e.Name == "viewpoint.bcfv").FullName).Element("PerspectiveCamera"));
    }

    private static BcfTopic Topic(ModelElement element) => new("k", "Başlık", "Etiket", "Açıklama", "C0392B", Revision, [element]);

    private static RevisionDiff Diff()
    {
        var calculator = new TakeoffCalculator(Rules, Measurement, Prices);
        return new(Ready("Rev A"), Ready("Rev B"), calculator.Calculate(RevA.Value), calculator.Calculate(RevB.Value), RevisionComparer.Compare(RevA.Value, RevB.Value, []));
    }

    private static ModelRevision Ready(string label)
    {
        var revision = ModelRevision.Create(Guid.Empty, 1, label, $"{label}.ifc", "k", 1, "s");
        revision.Complete("IFC4", 1, GeometryStatus.Done, null, null);
        return revision;
    }

    private static ZipArchive Open(byte[] content) => new(new MemoryStream(content));
    private static XElement Xml(ZipArchive zip, string name) { using var s = zip.GetEntry(name)!.Open(); return XDocument.Load(s).Root!; }
    private static string[] Names(XElement e) => e.Elements().Select(x => x.Name.LocalName).ToArray();
}
