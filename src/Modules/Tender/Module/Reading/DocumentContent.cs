namespace Modules.Tender.Reading;

/// <summary>Yüklenen dosyadan okunanlar. Her bilgi geldiği sayfayı taşır.</summary>
public record DocumentContent(IReadOnlyList<PageText> Pages, IReadOnlyList<BidItem> Items)
{
    /// <summary>Cetvelin altındaki toplam (KDV hariç). Yazılmamışsa null.</summary>
    public decimal? DeclaredTotal { get; init; }

    /// <summary>Metin katmanı olmayan (taranmış) sayfalar. Bunlar okunamaz ve kullanıcıya bildirilir.</summary>
    public IReadOnlyList<int> UnreadablePages => Pages.Where(p => p.Lines.Count == 0).Select(p => p.Number).ToList();
}

public record PageText(int Number, IReadOnlyList<string> Lines);

/// <summary>Teklif cetvelinin veya mahal listesi, tarif listesi gibi başka bir poz tablosunun satırı.</summary>
/// <param name="Table">Dosyadaki kaçıncı tablo. Aynı liste hem şartnamede hem sözleşmede bulunabilir.</param>
/// <param name="Page">PDF sayfası; Excel dosyasında satır numarası.</param>
/// <param name="IsBid">Tabloda birim fiyat veya tutar sütunu var: satır teklif cetvelindendir.</param>
/// <param name="Section">Satırın altında bulunduğu bölüm başlığı ("ÇATI KAPLAMALARI").</param>
/// <param name="RawQuantity">Dosyadaki yazım; sayı okunamadıysa <paramref name="Quantity"/> null olur.</param>
/// <param name="IsPercent">Miktarı yüzde olan kalem ("Nakliye %5").</param>
public record BidItem(
    int Page, string? No, string? Code, string Name, string Unit, string RawQuantity, decimal? Quantity, bool IsPercent,
    decimal? UnitPrice, decimal? Amount, string? Section, int Table, bool IsBid)
{
    /// <summary>Gerçek poz numarası. "İş Kalemi No" sütununda yalnız 1, 2, 3 yazan cetvellerde null'dır.</summary>
    public string? PozCode => Code is { Length: < 5 } && int.TryParse(Code, out _) ? null : Code;

    public string Label => PozCode ?? ((No ?? Code) is { } no ? $"Sıra {no}" : Name);
}
