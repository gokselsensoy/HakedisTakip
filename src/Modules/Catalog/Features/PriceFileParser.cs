using ClosedXML.Excel;
using FluentValidation;
using FluentValidation.Results;
using Modules.Catalog.Domain;
using SharedKernel;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Modules.Catalog.Features;

/// <summary>
/// Birim fiyat listesini Excel (.xlsx) veya CSV'den okur. Sütunlar başlık adından bulunur: Poz No, Tanım, Birim, Birim Fiyat.
/// Tek bir satır bile hatalıysa liste alınmaz; bütün hatalar satır numarasıyla birlikte döner.
/// </summary>
public static partial class PriceFileParser
{
    private const int MaxRows = 50_000;
    private const int MaxReportedErrors = 50;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly (string Name, string[] Headers)[] Columns =
    [
        ("Poz No", ["pozno", "poz", "pozkodu", "pozcode"]),
        ("Tanım", ["tanım", "tanim", "tanımı", "açıklama", "aciklama", "description"]),
        ("Birim", ["birim", "birimi", "ölçübirimi", "unit"]),
        ("Birim Fiyat", ["birimfiyat", "birimfiyatı", "birimfiyati", "fiyat", "unitprice"]),
    ];

    public static IReadOnlyList<PriceRow> Parse(Stream content, string fileName)
    {
        var rows = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".xlsx" => ReadExcel(content),
            ".csv" => ReadCsv(content),
            _ => throw Invalid("Dosya", "Yalnız .xlsx veya .csv dosyası yüklenebilir.")
        };

        if (rows.Count == 0)
            throw Invalid("Dosya", "Dosyada satır bulunamadı.");
        if (rows.Count > MaxRows)
            throw Invalid("Dosya", $"En fazla {MaxRows:N0} satır yüklenebilir.");

        var header = rows[0].Cells.Select(NormalizeHeader).ToArray();
        var index = Columns.Select(c => Array.FindIndex(header, c.Headers.Contains)).ToArray();
        var missing = Columns.Where((_, i) => index[i] < 0).Select(c => c.Name).ToArray();
        if (missing.Length > 0)
            throw Invalid("Başlık", $"Şu sütunlar bulunamadı: {string.Join(", ", missing)}.");

        var result = new List<PriceRow>();
        var errors = new List<ValidationFailure>();
        var firstRowByCode = new Dictionary<string, int>();

        foreach (var (rowNo, cells) in rows.Skip(1).Where(r => r.Cells.Any(c => !string.IsNullOrWhiteSpace(c))))
        {
            string Cell(int column) => index[column] < cells.Length ? cells[index[column]].Trim() : string.Empty;
            void Error(string message) => errors.Add(new($"Satır {rowNo}", $"Satır {rowNo}: {message}"));

            var description = Cell(1);
            var unit = MeasureUnit.Normalize(Cell(2));

            if (!PozCode.TryParse(Cell(0), out var code)) Error("poz no boş veya çok uzun.");
            else if (!firstRowByCode.TryAdd(code.Value, rowNo)) Error($"{code} pozu {firstRowByCode[code.Value]}. satırda da var.");
            if (description.Length is 0 or > UnitPriceItem.DescriptionMaxLength) Error("tanım boş veya 500 karakterden uzun.");
            if (unit.Length is 0 or > UnitPriceItem.UnitMaxLength) Error("birim boş veya çok uzun.");
            if (!TryParsePrice(Cell(3), out var price)) Error($"birim fiyat okunamadı: '{Cell(3)}'.");
            else result.Add(new PriceRow(code.Value, description, unit, price));

            if (errors.Count >= MaxReportedErrors) break;
        }

        if (errors.Count > 0) throw new ValidationException(errors);
        return result.Count > 0 ? result : throw Invalid("Dosya", "Başlık satırının altında kalem yok.");
    }

    /// <summary>"1.234,56" ve "3.200" Türkçe biçimdir; nokta binlik ayırıcı olamayacak yerdeyse ("3200.50") ondalık sayılır.</summary>
    internal static bool TryParsePrice(string text, out decimal price)
    {
        text = text.Replace("₺", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Trim();
        var dotIsDecimal = !text.Contains(',') && text.Contains('.') && !DotThousands().IsMatch(text);
        var ok = decimal.TryParse(text, NumberStyles.Number, dotIsDecimal ? CultureInfo.InvariantCulture : Turkish, out price);
        price = Math.Round(price, 2, MidpointRounding.AwayFromZero);
        return ok && price > 0;
    }

    private static List<(int RowNo, string[] Cells)> ReadExcel(Stream content)
    {
        try
        {
            using var workbook = new XLWorkbook(content);
            var range = workbook.Worksheets.First().RangeUsed();
            if (range is null) return [];
            return range.Rows()
                .Take(MaxRows + 2)
                .Select(r => (r.RowNumber(), r.Cells().Select(CellText).ToArray()))
                .ToList();
        }
        catch (Exception ex) when (ex is not ValidationException)
        {
            throw Invalid("Dosya", "Excel dosyası okunamadı; dosya bozuk veya parola korumalı olabilir.");
        }

        // Sayısal hücre, görünen biçiminden değil gerçek değerinden okunur (yuvarlanmış gösterim fiyatı bozmasın).
        static string CellText(IXLCell cell) =>
            cell.Value.IsNumber ? ((decimal)cell.Value.GetNumber()).ToString(Turkish) : cell.GetString();
    }

    private static List<(int RowNo, string[] Cells)> ReadCsv(Stream content)
    {
        using var reader = new StreamReader(content, Encoding.UTF8);
        var rows = new List<(int, string[])>();
        var rowNo = 0;
        var separator = ';';
        while (reader.ReadLine() is { } line && rows.Count <= MaxRows + 1)
        {
            if (++rowNo == 1 && !line.Contains(';')) separator = line.Contains('\t') ? '\t' : ',';
            rows.Add((rowNo, SplitCsv(line, separator)));
        }
        return rows;
    }

    private static string[] SplitCsv(string line, char separator)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"' && quoted && i + 1 < line.Length && line[i + 1] == '"') { cell.Append('"'); i++; }
            else if (c == '"') quoted = !quoted;
            else if (c == separator && !quoted) { cells.Add(cell.ToString()); cell.Clear(); }
            else cell.Append(c);
        }
        cells.Add(cell.ToString());
        return [.. cells];
    }

    private static string NormalizeHeader(string text) =>
        HeaderNoise().Replace(text.ToLower(Turkish), string.Empty);

    private static ValidationException Invalid(string field, string message) => new([new ValidationFailure(field, message)]);

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex DotThousands();

    [GeneratedRegex(@"\(.*?\)|[\s._\-:]")]
    private static partial Regex HeaderNoise();
}
