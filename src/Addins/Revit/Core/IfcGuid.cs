namespace Addins.Revit;

/// <summary>
/// Guid'i IFC'nin 22 karakterlik GlobalId'sine çevirir. Revit'in IFC çıktısındaki kimlik, ExportUtils.GetExportId'nin verdiği
/// Guid'den bu yolla üretilir; böylece eklentideki eleman ile IFC dosyasındaki aynı kimliği taşır.
/// </summary>
public static class IfcGuid
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_$";

    public static string From(Guid guid)
    {
        // 128 bit: ilk karakter 2 bit, kalan 21 karakter 6'şar bit.
        var value = new UInt128(ulong.Parse(guid.ToString("N")[..16], System.Globalization.NumberStyles.HexNumber),
            ulong.Parse(guid.ToString("N")[16..], System.Globalization.NumberStyles.HexNumber));
        Span<char> text = stackalloc char[22];
        for (var i = text.Length - 1; i >= 0; i--, value >>= 6) text[i] = Alphabet[(int)(value & 63)];
        return new(text);
    }
}
