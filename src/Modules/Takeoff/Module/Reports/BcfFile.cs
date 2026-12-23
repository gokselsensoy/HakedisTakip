using Modules.Takeoff.Domain;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Modules.Takeoff.Reports;

/// <summary>BCF'deki bir konu: birlikte düzeltilecek elemanlar ve açıklaması.</summary>
/// <param name="Key">Konunun değişmeyen adı. Aynı revizyon yeniden dışa aktarılınca konu aynı kimliği alır, çoğalmaz.</param>
/// <param name="Color">"C0392B" gibi, büyük harfli RGB.</param>
internal record BcfTopic(string Key, string Title, string Label, string Description, string Color, ModelRevision Model, IReadOnlyList<ModelElement> Elements);

/// <summary>
/// buildingSMART BCF 2.1 dosyası (zip içinde XML). Öğelerin sırası şemadaki sıradır, değiştirilmemelidir:
/// https://github.com/buildingSMART/BCF-XML/tree/release_2_1
/// </summary>
internal static partial class BcfFile
{
    public const string ContentType = "application/octet-stream";
    /// <summary>Belge, seçimin yaklaşık bini aşmamasını ister; büyük seçim birçok programı yavaşlatır.</summary>
    public const int MaxSelection = 500;
    private const double FieldOfView = 60; // şemanın izin verdiği aralık 45–60

    public static byte[] Create(string author, IReadOnlyList<BcfTopic> topics)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "bcf.version", new XElement("Version", new XAttribute("VersionId", "2.1"), new XElement("DetailedVersion", "2.1")));
            for (var i = 0; i < topics.Count; i++)
            {
                var topic = topics[i];
                var id = IdOf($"{topic.Model.Id}|{topic.Key}");
                var selected = topic.Elements.Where(e => IfcGuid().IsMatch(e.GlobalId)).Take(MaxSelection).ToList();
                // Görünüm noktası sonradan değiştirilemez; elemanlar değişince yeni kimlik alır.
                var viewpoint = selected.Count == 0 ? (Guid?)null : IdOf($"{id}|{string.Join(',', selected.Select(e => e.GlobalId))}");
                zip.CreateEntry($"{id}/");
                Write(zip, $"{id}/markup.bcf", Markup(topic, id, i + 1, author, viewpoint));
                if (viewpoint is { } v) Write(zip, $"{id}/viewpoint.bcfv", VisualizationInfo(v, topic.Color, selected));
            }
        }
        return stream.ToArray();
    }

    private static XElement Markup(BcfTopic topic, Guid id, int index, string author, Guid? viewpoint) => new("Markup",
        new XElement("Header", new XElement("File", new XElement("Filename", Clean(topic.Model.FileName)), new XElement("Date", Date(topic.Model.CreatedAt)))),
        new XElement("Topic", new XAttribute("Guid", id), new XAttribute("TopicType", "Issue"), new XAttribute("TopicStatus", "Open"),
            new XElement("Title", Clean(topic.Title)),
            new XElement("Index", index),
            new XElement("Labels", Clean(topic.Label)),
            new XElement("CreationDate", Date(topic.Model.CreatedAt)),
            new XElement("CreationAuthor", Clean(author)),
            new XElement("Description", Clean(topic.Description) + (topic.Elements.Count > MaxSelection ? $"\nİlk {MaxSelection} eleman seçilidir." : ""))),
        viewpoint is null ? null : new XElement("Viewpoints", new XAttribute("Guid", viewpoint), new XElement("Viewpoint", "viewpoint.bcfv")));

    private static XElement VisualizationInfo(Guid id, string color, List<ModelElement> elements)
    {
        IEnumerable<XElement> Components() => elements.Select(e => new XElement("Component", new XAttribute("IfcGuid", e.GlobalId)));
        return new("VisualizationInfo", new XAttribute("Guid", id),
            new XElement("Components",
                new XElement("Selection", Components()),
                new XElement("Visibility", new XAttribute("DefaultVisibility", true)),
                new XElement("Coloring", new XElement("Color", new XAttribute("Color", color), Components()))),
            Camera(elements.Select(e => e.Geometry).OfType<ElementGeometry>().ToList()));
    }

    /// <summary>Elemanların hepsini güneybatıdan ve yukarıdan gören kamera. Geometri yoksa yazılmaz; program seçime kendisi yaklaşır.</summary>
    private static XElement? Camera(List<ElementGeometry> geometries)
    {
        if (geometries.Count == 0) return null;
        double[] min = new double[3], max = new double[3];
        for (var i = 0; i < 3; i++) (min[i], max[i]) = (geometries.Min(g => g.Min[i]), geometries.Max(g => g.Max[i]));
        var radius = Math.Max(1, Math.Sqrt(Enumerable.Range(0, 3).Sum(i => Math.Pow(max[i] - min[i], 2))) / 2);
        // Yatay görüş açısı 60°; geniş ekranda düşey açı daha dardır, bu yüzden pay bırakılır.
        var distance = radius / Math.Sin(FieldOfView / 2 * Math.PI / 180) * 1.6;
        double[] direction = [0.6, 0.6, -Math.Sqrt(0.28)]; // birim vektör
        var horizontal = Math.Sqrt(0.72);
        double[] up = [direction[0] * Math.Sqrt(0.28) / horizontal, direction[1] * Math.Sqrt(0.28) / horizontal, horizontal]; // yöne dik
        var eye = Enumerable.Range(0, 3).Select(i => (min[i] + max[i]) / 2 - direction[i] * distance).ToArray();
        return new("PerspectiveCamera", Vector("CameraViewPoint", eye), Vector("CameraDirection", direction), Vector("CameraUpVector", up),
            new XElement("FieldOfView", FieldOfView));
    }

    private static XElement Vector(string name, double[] v) =>
        new(name, new XElement("X", Math.Round(v[0], 6)), new XElement("Y", Math.Round(v[1], 6)), new XElement("Z", Math.Round(v[2], 6)));

    private static void Write(ZipArchive zip, string name, XElement root)
    {
        using var stream = zip.CreateEntry(name).Open();
        using var writer = XmlWriter.Create(stream, new() { Encoding = new UTF8Encoding(false), Indent = true });
        new XDocument(root).Save(writer);
    }

    private static string Date(DateTime utc) => utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);

    private static Guid IdOf(string text) => new(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16));

    /// <summary>Modeldeki adlarda XML'e yazılamayan denetim karakteri bulunabilir.</summary>
    private static string Clean(string text) =>
        string.Concat(text.EnumerateRunes().Where(r => !r.IsBmp || XmlConvert.IsXmlChar((char)r.Value)).Select(r => r.ToString()));

    [GeneratedRegex("^[0-9A-Za-z_$]{22}$")]
    private static partial Regex IfcGuid();
}
