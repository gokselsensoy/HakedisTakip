using ClosedXML.Excel;
using Modules.Tender.Checks;
using Modules.Tender.Domain;
using Modules.Tender.Reading;

namespace Modules.Tender.Reports;

/// <summary>Kontrol sonucu: bulgular, şartname bilgileri ve cetvel ayrı sayfalarda.</summary>
internal static class TenderExcelReport
{
    public static byte[] Create(TenderFile tender, TenderReport report, ModelComparison? comparison = null)
    {
        using var workbook = new XLWorkbook();

        var findings = Sheet(workbook, "Bulgular", "Önem", "Kural", "Bulgu", "Açıklama", "Belge", "Sayfa", "Alıntı");
        foreach (var f in report.Findings)
        {
            var source = f.Sources.FirstOrDefault();
            Row(findings, SeverityName(f.Severity), f.Rule, f.Title, f.Detail, source?.Document, source?.Page, string.Join("\n", f.Sources.Select(s => $"s. {s.Page}: {s.Quote}")));
        }
        findings.Cell(findings.LastRowUsed()!.RowNumber() + 2, 1).Value =
            $"{tender.Name}. Bu rapor karar destek amaçlıdır; tespitler ihale belgeleriyle karşılaştırılmalıdır.";

        var fields = Sheet(workbook, "Şartname bilgileri", "Bilgi", "Değer", "Belge", "Madde", "Sayfa", "Alıntı");
        foreach (var (_, document, f) in report.Fields)
            Row(fields, f.Label, f.Status switch { FieldStatus.Found => f.Value, FieldStatus.Blank => "Boş bırakılmış", _ => "Bulunamadı" },
                f.Status == FieldStatus.NotFound ? null : document, f.Clause, f.Page, f.Quote);

        var items = Sheet(workbook, "Cetvel", "Bölüm", "Sıra", "Poz", "İşin adı", "Birim", "Miktar", "Teklif birim fiyatı", "Teklif tutarı", "Sayfa");
        foreach (var (i, _, price, amount) in report.Items)
            Row(items, i.Section, i.No, i.PozCode, i.Name, i.Unit, i.Quantity, price, amount, i.Page);

        if (comparison is not null)
        {
            var compared = Sheet(workbook, "Model karşılaştırması", "Durum", "Poz", "İşin adı", "Birim", "Cetvel miktarı", "Model miktarı",
                "Fark (model − cetvel)", "Fark %", "Birim fiyat", "Tutar farkı", "Not");
            foreach (var r in comparison.Rows)
                Row(compared, StatusName(r.Status), r.Label, r.Name, r.Unit, r.TenderQuantity, r.ModelQuantity, r.Difference, r.DifferencePercent, r.UnitPrice, r.AmountDifference, r.Note);
            var note = compared.LastRowUsed()!.RowNumber() + 2;
            foreach (var m in comparison.Models)
                compared.Cell(note++, 1).Value = $"{m.Model} {m.Revision}: {m.ElementCount} elemanın {m.UnmappedCount} tanesi poza bağlı değil, {m.WarningCount} tanesinde uyarı var.";
            compared.Cell(note, 1).Value = $"%{comparison.TolerancePercent.ToString("0.##", Text.Turkish)} fark uyumlu sayıldı. Modelde çizilmeyen veya poza bağlanmayan iş model miktarına girmez.";
        }

        foreach (var sheet in workbook.Worksheets)
        {
            sheet.Columns().AdjustToContents(1, 200, 8, 70);
            sheet.CellsUsed().Style.Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Top);
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static IXLWorksheet Sheet(XLWorkbook workbook, string name, params string[] headers)
    {
        var sheet = workbook.AddWorksheet(name);
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        sheet.Row(1).Style.Font.SetBold();
        sheet.SheetView.FreezeRows(1);
        return sheet;
    }

    /// <summary>Metin hücreleri hep metin olarak yazılır; belgeden gelen "=…" formül sayılmaz.</summary>
    private static void Row(IXLWorksheet sheet, params object?[] values)
    {
        var row = sheet.LastRowUsed()!.RowNumber() + 1;
        for (var i = 0; i < values.Length; i++)
            sheet.Cell(row, i + 1).Value = values[i] switch { null => Blank.Value, decimal d => d, int n => n, var v => v.ToString() };
    }

    private static string StatusName(ComparisonStatus status) => status switch
    {
        ComparisonStatus.TenderLower => "Cetvelde az",
        ComparisonStatus.TenderHigher => "Cetvelde fazla",
        ComparisonStatus.OnlyModel => "Cetvelde yok",
        ComparisonStatus.OnlyTender => "Modelde yok",
        ComparisonStatus.Match => "Uyumlu",
        _ => "Karşılaştırılamadı"
    };

    private static string SeverityName(Severity severity) => severity switch { Severity.Error => "Hata", Severity.Warning => "Uyarı", _ => "Bilgi" };
}
