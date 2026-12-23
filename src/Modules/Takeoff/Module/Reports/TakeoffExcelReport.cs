using ClosedXML.Excel;
using Modules.Catalog.Contracts;
using Modules.Takeoff.Calculation;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Features;

namespace Modules.Takeoff.Reports;

/// <summary>
/// Metraj cetveli: "Keşif Özeti" (poz toplamları), "Metraj Cetveli" (poz → kat → eleman) ve "Eksikler" (poza bağlanmayan veya
/// uyarısı olan elemanlar). Rakamlar değer olarak yazılır; hepsi TakeoffCalculator'dan gelir.
/// </summary>
internal static class TakeoffExcelReport
{
    private const string QuantityFormat = "#,##0.000";
    private const string MoneyFormat = "#,##0.00 \"₺\"";
    private static readonly XLColor HeaderColor = XLColor.FromHtml("#DDEBF7");
    private static readonly XLColor GroupColor = XLColor.FromHtml("#F2F2F2");

    public static byte[] Create(string modelName, ModelRevision revision, DateOnly priceDate, MeasurementRules rules, TakeoffResult result)
    {
        using var workbook = new XLWorkbook();
        Summary(workbook.AddWorksheet("Keşif Özeti"), modelName, revision, priceDate, rules, result);
        Details(workbook.AddWorksheet("Metraj Cetveli"), result);
        Missing(workbook.AddWorksheet("Eksikler"), result);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void Summary(IXLWorksheet ws, string modelName, ModelRevision revision, DateOnly priceDate, MeasurementRules rules, TakeoffResult result)
    {
        Widths(ws, 16, 62, 9, 14, 16, 20);
        ws.Cell(1, 1).Value = $"{modelName} — {revision.Label} metrajı";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = $"Birim fiyat tarihi: {priceDate:dd.MM.yyyy}";
        ws.Cell(3, 1).Value = $"Ölçü kuralları: {rules.Name}{(rules.IsVerified ? "" : " (doğrulanmamış)")}";
        ws.Cell(4, 1).Value = $"Dosya: {revision.FileName} (SHA-256 {revision.Sha256[..12]}…)";

        var r = Header(ws, 6, "Poz No", "Tanım", "Birim", "Miktar", "Birim Fiyat", "Tutar");
        foreach (var total in result.Totals)
        {
            ws.Cell(r, 1).Value = total.PozCode;
            ws.Cell(r, 2).Value = total.Description ?? "(birim fiyat listesinde yok)";
            ws.Cell(r, 2).Style.Alignment.WrapText = true;
            ws.Cell(r, 3).Value = total.Unit;
            Number(ws.Cell(r, 4), total.Quantity, QuantityFormat);
            if (total.UnitPrice is { } price) Number(ws.Cell(r, 5), price, MoneyFormat);
            if (total.Amount is { } amount) Number(ws.Cell(r, 6), amount, MoneyFormat);
            r++;
        }
        ws.Cell(r, 5).Value = "Toplam";
        Number(ws.Cell(r, 6), result.TotalAmount, MoneyFormat);
        ws.Range(r, 5, r, 6).Style.Font.SetBold();
        Page(ws, 6);
    }

    private static void Details(IXLWorksheet ws, TakeoffResult result)
    {
        Widths(ws, 16, 22, 30, 32, 12, 14, 9, 14);
        var r = Header(ws, 1, "Poz No", "Kat", "Eleman", "Tip", "Sınıf", "Miktar", "Birim", "Kaynak");
        var descriptions = result.Totals.ToDictionary(t => t.PozCode);
        var lines = result.Elements.SelectMany(e => e.Lines.Select(l => (e.Element, Line: l)));
        foreach (var poz in lines.GroupBy(x => x.Line.PozCode).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var total = descriptions[poz.Key];
            Group(ws, r++, 8, $"{poz.Key}  {total.Description}", total.Quantity, bold: true);
            foreach (var storey in poz.GroupBy(x => x.Element.Storey)) // elemanlar kat kotuna göre sıralı gelir
            {
                foreach (var (element, line) in storey)
                {
                    ws.Cell(r, 1).Value = line.PozCode;
                    ws.Cell(r, 2).Value = element.Storey ?? "(katsız)";
                    ws.Cell(r, 3).Value = element.DisplayName;
                    ws.Cell(r, 4).Value = element.TypeName;
                    ws.Cell(r, 5).Value = element.IfcClass[3..];
                    Number(ws.Cell(r, 6), line.Quantity, QuantityFormat);
                    ws.Cell(r, 7).Value = line.Unit;
                    ws.Cell(r, 8).Value = line.Source switch { QuantitySource.Model => "Model", QuantitySource.Geometry => "Geometri", _ => "Oran" };
                    r++;
                }
                Group(ws, r++, 8, $"{storey.Key ?? "(katsız)"} toplamı", storey.Sum(x => x.Line.Quantity), bold: false);
            }
        }
        Page(ws, 1);
    }

    private static void Missing(IXLWorksheet ws, TakeoffResult result)
    {
        Widths(ws, 22, 30, 32, 16, 80);
        var r = Header(ws, 1, "Kat", "Eleman", "Tip", "Sınıf", "Sorun");
        foreach (var e in result.Elements)
            foreach (var message in e.Issues.Select(i => i.Message).Concat(e.Layer == MappingLayer.None ? ["Hiçbir poza bağlanmadı."] : []))
            {
                ws.Cell(r, 1).Value = e.Element.Storey ?? "(katsız)";
                ws.Cell(r, 2).Value = e.Element.DisplayName;
                ws.Cell(r, 3).Value = e.Element.TypeName;
                ws.Cell(r, 4).Value = e.Element.IfcClass[3..];
                ws.Cell(r, 5).Value = message;
                r++;
            }
        if (r == 2) ws.Cell(r, 1).Value = "Eksik veya uyarı yok.";
        Page(ws, 1);
    }

    private static int Header(IXLWorksheet ws, int row, params string[] titles)
    {
        for (var i = 0; i < titles.Length; i++) ws.Cell(row, i + 1).Value = titles[i];
        ws.Range(row, 1, row, titles.Length).Style.Font.SetBold().Fill.SetBackgroundColor(HeaderColor);
        ws.SheetView.FreezeRows(row);
        return row + 1;
    }

    private static void Group(IXLWorksheet ws, int row, int columns, string text, decimal quantity, bool bold)
    {
        ws.Cell(row, bold ? 1 : 3).Value = text;
        Number(ws.Cell(row, 6), quantity, QuantityFormat);
        var style = ws.Range(row, 1, row, columns).Style;
        style.Fill.BackgroundColor = GroupColor;
        style.Font.Bold = bold;
        style.Font.Italic = !bold;
    }

    private static void Number(IXLCell cell, decimal value, string format)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = format;
    }

    private static void Widths(IXLWorksheet ws, params double[] widths)
    {
        for (var i = 0; i < widths.Length; i++) ws.Column(i + 1).Width = widths[i];
    }

    private static void Page(IXLWorksheet ws, int headerRow)
    {
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
    }
}
