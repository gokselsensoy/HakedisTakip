using BuildingBlocks.Infrastructure.Files;
using SharedKernel;

namespace Modules.Tender.Reading;

/// <summary>Excel veya CSV cetveli: firmanın fiyatladığı teklif ya da PDF'i okunamayan idare cetveli.</summary>
public static class ExcelScheduleReader
{
    private static readonly string[] No = ["sırano", "sno", "sıra", "no"];
    private static readonly string[] Code = ["pozno", "poz", "pozkodu", "işkalemino"];
    private static readonly string[] Name = ["işkalemininadıvekısaaçıklaması", "işkalemininadı", "işinadı", "tanım", "açıklama", "imalatıncinsi", "işkalemi", "adı"];
    private static readonly string[] Unit = ["birim", "birimi", "ölçübirimi", "ölçü"];
    private static readonly string[] Quantity = ["miktar", "miktarı"];
    private static readonly string[] UnitPrice = ["teklifedilenbirimfiyat", "teklifbirimfiyat", "teklifbirimfiyatı", "birimfiyat", "birimfiyatı"];
    private static readonly string[] Amount = ["tutar", "tutarı", "toplamtutar", "toplamtutarı"];

    public static DocumentContent Read(Stream content, string fileName)
    {
        var table = TableFile.Read(content, fileName, [.. No, .. Code, .. Name, .. Unit, .. Quantity, .. UnitPrice, .. Amount]);
        var (no, code, name, unit, quantity, price, amount) =
            (table.Find(No), table.Find(Code), table.Find(Name), table.Find(Unit), table.Find(Quantity), table.Find(UnitPrice), table.Find(Amount));
        var missing = new[] { (name, "İş Kaleminin Adı"), (unit, "Birimi"), (quantity, "Miktarı") }.Where(c => c.Item1 < 0).Select(c => c.Item2).ToList();
        if (missing.Count > 0) throw TableFile.Invalid("Dosya", $"Şu sütunlar bulunamadı: {string.Join(", ", missing)}.");

        var items = new List<BidItem>();
        decimal? total = null;
        string? section = null;
        foreach (var row in table.Rows)
        {
            var hasQuantity = row[quantity].Any(char.IsDigit);
            if (!hasQuantity && row.Cells.Any(c => Text.Normalize(c).Contains("toplam")))
            {
                total = Number(row[amount]) ?? row.Cells.Select(Number).LastOrDefault(n => n is not null);
                continue;
            }
            if (!hasQuantity && row[unit].Length == 0)
            {
                section = row[name].Length > 0 ? row[name] : row.Cells.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));
                continue;
            }
            var isPercent = row[unit].Contains('%') || row[quantity].Contains('%');
            items.Add(new(row.RowNo, Empty(row[no]), Empty(row[code]), row[name], isPercent ? "%" : MeasureUnit.Normalize(row[unit].TrimEnd('.')),
                row[quantity], Number(row[quantity].Trim('%', ' ')), isPercent, Number(row[price]), Number(row[amount]), section, 1, true));
        }
        return new([], items) { DeclaredTotal = total };
    }

    private static decimal? Number(string text) => TableFile.TryParseNumber(text, out var value) ? value : null;
    private static string? Empty(string text) => text.Length == 0 ? null : text;
}
