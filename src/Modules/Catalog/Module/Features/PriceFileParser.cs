using BuildingBlocks.Infrastructure.Files;
using FluentValidation;
using FluentValidation.Results;
using Modules.Catalog.Domain;
using SharedKernel;

namespace Modules.Catalog.Features;

/// <summary>
/// Birim fiyat listesini Excel (.xlsx) veya CSV'den okur. Sütunlar başlık adından bulunur: Poz No, Tanım, Birim, Birim Fiyat.
/// Tek bir satır bile hatalıysa liste alınmaz; bütün hatalar satır numarasıyla birlikte döner.
/// </summary>
public static class PriceFileParser
{
    private const int MaxReportedErrors = 50;

    private static readonly (string Name, string[] Headers)[] Columns =
    [
        ("Poz No", ["pozno", "poz", "pozkodu", "pozcode"]),
        ("Tanım", ["tanım", "tanim", "tanımı", "açıklama", "aciklama", "description"]),
        ("Birim", ["birim", "birimi", "ölçübirimi", "unit"]),
        ("Birim Fiyat", ["birimfiyat", "birimfiyatı", "birimfiyati", "fiyat", "unitprice"]),
    ];

    public static IReadOnlyList<PriceRow> Parse(Stream content, string fileName)
    {
        var table = TableFile.Read(content, fileName, Columns.SelectMany(c => c.Headers));
        var index = Columns.Select(c => table.Find(c.Headers)).ToArray();
        var missing = Columns.Where((_, i) => index[i] < 0).Select(c => c.Name).ToArray();
        if (missing.Length > 0)
            throw TableFile.Invalid("Başlık", $"Şu sütunlar bulunamadı: {string.Join(", ", missing)}.");

        var result = new List<PriceRow>();
        var errors = new List<ValidationFailure>();
        var firstRowByCode = new Dictionary<string, int>();

        foreach (var row in table.Rows)
        {
            var rowNo = row.RowNo;
            string Cell(int column) => row[index[column]];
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
        return result.Count > 0 ? result : throw TableFile.Invalid("Dosya", "Başlık satırının altında kalem yok.");
    }

    internal static bool TryParsePrice(string text, out decimal price)
    {
        var ok = TableFile.TryParseNumber(text, out price);
        price = Math.Round(price, 2, MidpointRounding.AwayFromZero);
        return ok && price > 0;
    }
}
