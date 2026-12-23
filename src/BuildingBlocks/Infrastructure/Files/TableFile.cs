using ClosedXML.Excel;
using FluentValidation;
using FluentValidation.Results;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BuildingBlocks.Infrastructure.Files
{
    public record TableRow(int RowNo, string[] Cells)
    {
        /// <summary>Sütun bulunamadıysa (index &lt; 0) veya satır kısaysa boş metin.</summary>
        public string this[int index] => index >= 0 && index < Cells.Length ? Cells[index].Trim() : string.Empty;
    }

    /// <summary>
    /// Excel (.xlsx) veya CSV'den okunan tablo. Başlık satırı, aranan sütun adlarının en çok bulunduğu satırdır;
    /// böylece üstünde firma adı, tarih gibi satırlar olan dosyalar da okunur.
    /// </summary>
    public sealed partial class TableFile
    {
        public const int MaxRows = 50_000;
        private const int HeaderSearchRows = 20;
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public string[] Headers { get; }
        public IReadOnlyList<TableRow> Rows { get; }

        private readonly string[] _normalized;

        private TableFile(string[] headers, IReadOnlyList<TableRow> rows)
        {
            Headers = headers;
            Rows = rows;
            _normalized = headers.Select(NormalizeHeader).ToArray();
        }

        /// <param name="aliases">Aranan bütün sütun adları (normalize edilmiş: küçük harf, boşluksuz).</param>
        public static TableFile Read(Stream content, string fileName, IEnumerable<string> aliases)
        {
            var rows = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".xlsx" => ReadExcel(content),
                ".csv" => ReadCsv(content),
                _ => throw Invalid("Dosya", "Yalnız .xlsx veya .csv dosyası yüklenebilir.")
            };
            if (rows.Count == 0) throw Invalid("Dosya", "Dosyada satır bulunamadı.");
            if (rows.Count > MaxRows + 1) throw Invalid("Dosya", $"En fazla {MaxRows:N0} satır yüklenebilir.");

            var known = aliases.ToHashSet();
            var header = rows.Take(HeaderSearchRows)
                .Select((r, i) => (Index: i, Score: r.Cells.Count(c => known.Contains(NormalizeHeader(c)))))
                .MaxBy(x => x.Score).Index; // eşitlikte ilk satır
            return new(rows[header].Cells.Select(c => c.Trim()).ToArray(),
                rows.Skip(header + 1).Where(r => r.Cells.Any(c => !string.IsNullOrWhiteSpace(c))).ToList());
        }

        /// <summary>Sütunun sırası; bulunamazsa −1.</summary>
        public int Find(params string[] names) => Array.FindIndex(_normalized, h => names.Any(n => NormalizeHeader(n) == h));

        /// <summary>"1.234,56" ve "3.200" Türkçe biçimdir; nokta binlik ayırıcı olamayacak yerdeyse ("3200.50") ondalık sayılır.</summary>
        public static bool TryParseNumber(string text, out decimal value)
        {
            text = text.Replace("₺", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Trim();
            var dotIsDecimal = !text.Contains(',') && text.Contains('.') && !DotThousands().IsMatch(text);
            return decimal.TryParse(text, NumberStyles.Number, dotIsDecimal ? CultureInfo.InvariantCulture : Turkish, out value);
        }

        public static ValidationException Invalid(string field, string message) => new([new ValidationFailure(field, message)]);

        public static string NormalizeHeader(string text) => HeaderNoise().Replace(text.ToLower(Turkish), string.Empty);

        private static List<TableRow> ReadExcel(Stream content)
        {
            try
            {
                using var workbook = new XLWorkbook(content);
                var range = workbook.Worksheets.First().RangeUsed();
                if (range is null) return [];
                return range.Rows()
                    .Take(MaxRows + 2)
                    .Select(r => new TableRow(r.RowNumber(), r.Cells().Select(CellText).ToArray()))
                    .ToList();
            }
            catch (Exception ex) when (ex is not ValidationException)
            {
                throw Invalid("Dosya", "Excel dosyası okunamadı; dosya bozuk veya parola korumalı olabilir.");
            }

            // Sayısal hücre, görünen biçiminden değil gerçek değerinden okunur (yuvarlanmış gösterim fiyatı bozmasın).
            static string CellText(IXLCell cell) =>
                cell.Value.IsNumber ? ((decimal)cell.Value.GetNumber()).ToString(Turkish)
                : cell.Value.IsDateTime ? cell.Value.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : cell.GetString();
        }

        private static List<TableRow> ReadCsv(Stream content)
        {
            using var reader = new StreamReader(content, Encoding.UTF8);
            var rows = new List<TableRow>();
            var rowNo = 0;
            var separator = ';';
            while (reader.ReadLine() is { } line && rows.Count <= MaxRows + 1)
            {
                if (++rowNo == 1 && !line.Contains(';')) separator = line.Contains('\t') ? '\t' : ',';
                rows.Add(new(rowNo, SplitCsv(line, separator)));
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

        [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})+$")]
        private static partial Regex DotThousands();

        [GeneratedRegex(@"\(.*?\)|[\s._\-:]")]
        private static partial Regex HeaderNoise();
    }
}
