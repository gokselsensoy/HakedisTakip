using SharedKernel;
using System.Globalization;
using System.Text.RegularExpressions;
using UglyToad.PdfPig.Content;

namespace Modules.Tender.Reading;

/// <summary>
/// Birim fiyat teklif cetvelini tablo çizgilerinden okur. Sütunlar başlık metninden bulunur, sıraları önemli değildir;
/// KİK015.5/Y formu da idarelerin kendi "Poz No / İşin Adı" listeleri de okunur. Kelime tahmini yapılmaz:
/// okunamayan miktar boş kalır ve denetimde bulgu olur.
/// </summary>
internal sealed partial class BidScheduleReader
{
    private enum Column { No, Code, Name, Unit, Quantity, UnitPrice, Amount }

    private sealed record Header(double Bottom, IReadOnlyDictionary<Column, (double Left, double Right)> Columns);

    private readonly List<BidItem> _items = [];
    private Header? _current; // başlıksız devam sayfası bir önceki tablonun sütunlarını kullanır
    private string? _section;
    private int _table;

    public IReadOnlyList<BidItem> Items => _items;
    /// <summary>"Toplam" satırındaki tutarların toplamı (bölüm bölüm toplanan cetveller için).</summary>
    public decimal? DeclaredTotal { get; private set; }

    public void Read(Page page, IReadOnlyList<Word> words)
    {
        var grid = new PageGrid(page);
        var cells = words.GroupBy(w => Rounded(grid.CellAt(w.BoundingBox.Centroid.X, w.BoundingBox.Centroid.Y)))
            .Select(g => (Cell: g.Key, Words: g.ToList())).ToList();
        var headers = FindHeaders(cells);

        if (_current is not null && (headers.Count == 0 || HasRowsAbove(cells, headers[0])))
        {
            var bottom = headers.Count > 0 ? headers[0].Bottom + 1 : 0;
            if (SameColumns(cells, _current)) ReadRows(page.Number, cells, _current, double.MaxValue, bottom, isContinuation: true);
            else if (headers.Count == 0) _current = null;
        }
        for (var i = 0; i < headers.Count; i++)
        {
            _current = headers[i];
            _section = null;
            _table++;
            ReadRows(page.Number, cells, _current, _current.Bottom, i + 1 < headers.Count ? headers[i + 1].Bottom : 0, isContinuation: false);
        }
    }

    private static List<Header> FindHeaders(List<(Cell Cell, List<Word> Words)> cells)
    {
        var titled = cells.Select(c => (c.Cell, Column: ColumnOf(Text.Key(Join(c.Words))))).Where(c => c.Column is not null).ToList();
        var headers = new List<Header>();
        foreach (var quantity in titled.Where(c => c.Column == Column.Quantity))
        {
            var row = titled.Where(c => c.Cell.Bottom < quantity.Cell.Top && c.Cell.Top > quantity.Cell.Bottom)
                .GroupBy(c => c.Column!.Value).ToDictionary(g => g.Key, g => g.OrderBy(c => c.Cell.Left).Select(c => (c.Cell.Left, c.Cell.Right)).First());
            if (row.ContainsKey(Column.Name) && row.ContainsKey(Column.Unit)) headers.Add(new(quantity.Cell.Bottom, row));
        }
        return headers.OrderByDescending(h => h.Bottom).ToList();
    }

    private static Column? ColumnOf(string title) => title switch
    {
        _ when title.Length > 90 => null,
        _ when title.StartsWith("miktar") => Column.Quantity,
        _ when title.Contains("birimfiyat") => Column.UnitPrice,
        _ when title.Contains("tutar") || title.Contains("toplamfiyat") => Column.Amount,
        _ when title.Contains("pozno") || title.Contains("kalemino") => Column.Code,
        _ when title.Contains("birim") => Column.Unit,
        _ when title is "sırano" or "sno" or "sıra" or "no" => Column.No,
        _ when title.Contains("adı") || title.Contains("cinsi") || title.Contains("açıklama") || title.Contains("tanım") => Column.Name,
        _ => null
    };

    private static bool HasRowsAbove(List<(Cell Cell, List<Word> Words)> cells, Header header) => cells.Any(c => c.Cell.Bottom > header.Bottom + 40);

    private static bool SameColumns(List<(Cell Cell, List<Word> Words)> cells, Header header)
    {
        var (left, right) = header.Columns[Column.Quantity];
        return cells.Any(c => Math.Abs(c.Cell.Left - left) < 4 && Math.Abs(c.Cell.Right - right) < 4);
    }

    private void ReadRows(int page, List<(Cell Cell, List<Word> Words)> cells, Header header, double top, double bottom, bool isContinuation)
    {
        var table = cells.Where(c => c.Cell.Top <= top + 2 && c.Cell.CenterY > bottom)
            .SelectMany(c => header.Columns.Where(h => c.Cell.CenterX > h.Value.Left && c.Cell.CenterX < h.Value.Right).Select(h => (Column: h.Key, c.Cell, c.Words)))
            .ToList();

        // Bazı cetvellerde "Birimi" ve "Miktarı" başlıkları yer değiştirmiştir; hangisinin sayı taşıdığına bakılır.
        if (NumericShare(Column.Unit) > 0.5 && NumericShare(Column.Quantity) < 0.5)
            table = table.Select(c => c with { Column = c.Column switch { Column.Unit => Column.Quantity, Column.Quantity => Column.Unit, var other => other } }).ToList();

        double NumericShare(Column column)
        {
            var texts = table.Where(c => c.Column == column).Select(c => Join(c.Words)).ToList();
            return texts.Count == 0 ? 0 : (double)texts.Count(t => char.IsDigit(t[0]) || t[0] == '%') / texts.Count;
        }

        // Satır yüksekliğini miktar veya ad hücresi belirler; tutar sütununun ara çizgileri satır sayılmaz.
        var rows = new List<(double Bottom, double Top)>();
        foreach (var column in new[] { Column.Quantity, Column.Unit, Column.Name })
        foreach (var c in table.Where(c => c.Column == column))
            if (!rows.Any(r => c.Cell.CenterY > r.Bottom && c.Cell.CenterY < r.Top || (r.Top + r.Bottom) / 2 > c.Cell.Bottom && (r.Top + r.Bottom) / 2 < c.Cell.Top))
                rows.Add((c.Cell.Bottom, c.Cell.Top));

        var first = isContinuation;
        foreach (var row in rows.OrderByDescending(r => r.Top))
        {
            string Value(Column column) => Join(table.Where(c => c.Column == column).SelectMany(c => c.Words)
                .Where(w => w.BoundingBox.Centroid.Y > row.Bottom && w.BoundingBox.Centroid.Y < row.Top));
            var (no, code, name, unit, quantity) = (Value(Column.No), Value(Column.Code), Value(Column.Name), Value(Column.Unit), Value(Column.Quantity));
            var isTotal = Text.Normalize($"{no} {code} {name} {unit}").Contains("toplam") && !quantity.Any(char.IsDigit);

            if (isTotal)
            {
                if (ParseNumber(Value(Column.Amount)) is { } total) DeclaredTotal = (DeclaredTotal ?? 0) + total;
                first = false;
                continue;
            }
            if (quantity.Any(char.IsDigit) || name.Length > 0 && MeasureUnit.IsKnown(UnitOf(unit)))
                _items.Add(Item(page, no, code, name, unit, quantity, Value(Column.UnitPrice), Value(Column.Amount),
                    header.Columns.ContainsKey(Column.UnitPrice) || header.Columns.ContainsKey(Column.Amount)));
            else if (name.Length > 0 && first && no.Length == 0 && code.Length == 0 && _items.Count > 0)
                _items[^1] = _items[^1] with { Name = $"{_items[^1].Name} {name}" }; // sayfa sonunda bölünen satırın devamı
            else if (name.Length > 0)
                _section = name;
            first = false;
        }
    }

    private BidItem Item(int page, string no, string code, string name, string unit, string raw, string unitPrice, string amount, bool isBid)
    {
        // "102,0" + "3" gibi hücre içinde bölünen sayı birleştirilir.
        var compact = raw.Replace(" ", "");
        var isPercent = compact.Contains('%') || unit.Contains('%');
        return new(page, NullIfEmpty(no), NullIfEmpty(code), name, isPercent ? "%" : UnitOf(unit), raw,
            ParseNumber(compact.Trim('%')), isPercent, ParseNumber(unitPrice), ParseNumber(amount), _section, _table, isBid);
    }

    /// <summary>Yandaki sütundan taşan harf ("D metrekare") birimi bozmasın diye tanınan son kelime alınır.</summary>
    private static string UnitOf(string text)
    {
        var unit = MeasureUnit.Normalize(text.Trim(' ', '[', ']'));
        var last = MeasureUnit.Normalize(unit.Split(' ')[^1]);
        return !MeasureUnit.IsKnown(unit) && MeasureUnit.IsKnown(last) ? last : unit;
    }

    /// <summary>Türkçe sayı: binlik nokta, ondalık virgül. "1.234" bin iki yüz otuz dörttür; "12.5" ise on iki buçuk.</summary>
    internal static decimal? ParseNumber(string text)
    {
        text = NumberNoise().Replace(text, "");
        if (text.Length == 0) return null;
        var decimalPoint = !text.Contains(',') && text.Contains('.') && !Thousands().IsMatch(text);
        return decimal.TryParse(text, NumberStyles.Number, decimalPoint ? CultureInfo.InvariantCulture : Text.Turkish, out var value) ? value : null;
    }

    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;

    private static Cell Rounded(Cell c) => new(Math.Round(c.Left), Math.Round(c.Right), Math.Round(c.Bottom), Math.Round(c.Top));

    private static string Join(IEnumerable<Word> words) => string.Join(' ', PdfReader.Lines(words));

    [GeneratedRegex(@"[\s₺]|TL")]
    private static partial Regex NumberNoise();

    [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})+$")]
    private static partial Regex Thousands();
}
