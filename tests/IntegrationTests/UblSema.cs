using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using UblSharp.Validation;

namespace IntegrationTests;

/// <summary>
/// OASIS UBL 2.1 fatura şeması (UblSharp.Validation paketine gömülü resmi XSD'ler). GİB'in schematron iş kurallarını denetlemez.
/// </summary>
internal static class UblSema
{
    private static readonly Lazy<XmlSchemaSet> Semalar = new(() =>
    {
        var kume = new XmlSchemaSet { XmlResolver = new GomuluCozucu() };
        // İmza şeması DTD içerir; import sırasında DTD kapalı olduğundan açıkça ve önce eklenir.
        using (var imza = XmlReader.Create((Stream)new GomuluCozucu().GetEntity(new("ubl:///UBL-xmldsig-core-schema-2.1.xsd"), null, null),
                   new() { DtdProcessing = DtdProcessing.Parse, XmlResolver = null }))
            kume.Add(null, imza);
        kume.Add(null, new Uri("ubl:///UBL-Invoice-2.1.xsd").ToString());
        kume.Compile();
        return kume;
    });

    public static List<string> Dogrula(XDocument belge)
    {
        var hatalar = new List<string>();
        // Yeniden okunur: Validate, elemanların yüklendiği haline değil metnine baksın.
        XDocument.Parse(belge.ToString()).Validate(Semalar.Value, (_, e) => hatalar.Add(e.Message));
        return hatalar;
    }

    /// <summary>Şemalar arası import'ları ağdan değil paketten okur.</summary>
    private sealed class GomuluCozucu : XmlResolver
    {
        private static readonly System.Reflection.Assembly Paket = typeof(UblDocumentValidator).Assembly;

        public override Uri ResolveUri(Uri? baseUri, string? relativeUri) => new("ubl:///" + relativeUri!.Split('/')[^1]);

        public override object GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn)
        {
            var ad = absoluteUri.AbsolutePath.Split('/')[^1];
            return Paket.GetManifestResourceStream(Paket.GetManifestResourceNames().Single(n => n.EndsWith("." + ad, StringComparison.OrdinalIgnoreCase)))!;
        }
    }
}
