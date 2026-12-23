using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TenderEval;

/// <summary>
/// Demo ve testler için uydurma bir ihale dosyası üretir (datasets/ihale). Kurum, iş ve fiyatlar hayalidir; metinler gerçek bir
/// belgeden alınmamıştır. İçine bilerek konan hatalar datasets/ihale/README.md'de listelenir.
/// </summary>
internal static class SyntheticTender
{
    private record Line(int No, string Code, string Name, string Unit, decimal Quantity, decimal Price);

    // 6 numara bilerek atlandı; 15.250.1111'in tarifi yok.
    private static readonly Line[] Lines =
    [
        new(1, "15.120.1101", "Makine ile her derinlikte yumuşak ve sert toprak kazılması", "m³", 1_250, 98),
        new(2, "15.150.1003", "C16/20 hazır beton dökülmesi, pompa ile (grobeton)", "m³", 85, 2_820),
        new(3, "15.150.1006", "C30/37 hazır beton dökülmesi, pompa ile", "m³", 640, 3_310),
        new(4, "15.160.1003", "Ø8-Ø12 nervürlü inşaat demiri, kesme, bükme, yerine koyma", "ton", 48.5m, 35_200),
        new(5, "15.180.1003", "Plywood ile düz yüzeyli betonarme kalıbı yapılması", "m²", 3_900, 575),
        new(7, "15.185.1005", "Çelik borudan kalıp iskelesi, 0-4 m", "m²", 5_200, 49.5m),
        new(8, "15.220.1012", "190 mm yatay delikli tuğla duvar yapılması", "m²", 1_480, 630),
        new(9, "15.250.1111", "Tesviye betonu ve şap yapılması, 5 cm", "m²", 1_100, 290),
        new(10, "15.270.1009", "Bitümlü membran ile iki kat su yalıtımı yapılması", "m²", 720, 480),
        new(11, "15.275.1101", "Çimento harcı ile kaba sıva yapılması", "m²", 4_300, 330),
        new(12, "15.380.1056", "60x60 cm porselen karo döşeme kaplaması yapılması", "m²", 1_050, 915),
        new(13, "15.540.1505", "Akrilik esaslı dış cephe boyası yapılması, iki kat", "m²", 1_900, 221)
    ];

    private static readonly (string Code, string Name, string Unit, string Body)[] Tariffs =
    [
        ("15.120.1101", "Makine ile her derinlikte yumuşak ve sert toprak kazılması", "m³", "Kazının yapılması, yüklenmesi ve proje kotuna getirilmesi."),
        ("15.150.1003", "C16/20 hazır beton dökülmesi, pompa ile (grobeton)", "m³", "Betonun temini, pompalanması ve mastarlanması."),
        ("15.150.1006", "C30/37 hazır beton dökülmesi, pompa ile", "m³", "Betonun temini, pompalanması, vibrasyonu ve kürü."),
        ("15.160.1003", "Ø8-Ø12 nervürlü inşaat demiri, kesme, bükme, yerine koyma", "ton", "Demirin temini, hazırlanması ve yerine bağlanması."),
        ("15.180.1003", "Plywood ile düz yüzeyli betonarme kalıbı yapılması", "m²", "Kalıbın hazırlanması, kurulması ve sökülmesi."),
        ("15.185.1005", "Çelik borudan kalıp iskelesi, 0-4 m", "m³", "İskelenin kurulması ve sökülmesi."),
        ("15.220.1012", "190 mm yatay delikli tuğla duvar yapılması", "m²", "Tuğlanın temini ve harçla örülmesi."),
        ("15.270.1009", "Bitümlü membran ile iki kat su yalıtımı yapılması", "m²", "Astar, iki kat membran ve bini yerlerinin kaynatılması."),
        ("15.275.1101", "Çimento harcı ile kaba sıva yapılması", "m²", "Yüzeyin ıslatılması ve harcın mastarında çekilmesi."),
        ("15.341.1003", "5 cm XPS levha ile dış cephe ısı yalıtımı yapılması", "m²", "Levhanın yapıştırılması, dübellenmesi ve filelenmesi."),
        ("15.380.1056", "60x60 cm porselen karo döşeme kaplaması yapılması", "m²", "Karonun yapıştırılması ve derz dolgusu."),
        ("15.540.1505", "Akrilik esaslı dış cephe boyası yapılması, iki kat", "m²", "Astar ve iki kat boya uygulanması.")
    ];

    private static readonly (string Title, string[] Clauses)[] Specification =
    [
        ("İdareye ilişkin bilgiler", ["İdarenin adı: Örnek Belediyesi (hayali kurum).", "Adresi: Örnek Mahallesi, Deneme Caddesi No: 1."]),
        ("İhale konusu işe ilişkin bilgiler", ["İşin adı: Örnek Mahalle Kreşi yapım işi.", "Yapılacağı yer: Örnek Mahallesi."]),
        ("Yeterlik kriterleri", ["Teklif edilen bedelin % 60 oranından az olmamak üzere iş deneyim belgesi sunulur.", "Bu ihalede benzer iş olarak kabul edilecek işler: Bu madde boş bırakılmıştır."]),
        ("Teklif ve sözleşme türü", ["Teklifler, her iş kaleminin miktarı ile birim fiyatının çarpımı üzerinden verilir ve birim fiyat sözleşme imzalanır."]),
        ("Kısmi teklif verilmesi", ["Bu ihalede işin tamamı için teklif verilecektir."]),
        ("Tekliflerin geçerlilik süresi", ["Teklifler ihale tarihinden itibaren 90 (doksan) takvim günü geçerlidir."]),
        ("Geçici teminat", ["İstekliler teklif bedelinin % 3'ünden az olmayan geçici teminat verir."]),
        ("Kesin teminat", ["Sözleşme imzalanmadan önce ihale bedelinin % 6'sı oranında kesin teminat alınır."]),
        ("Alt yükleniciler", ["İdarenin onayı ile alt yüklenici çalıştırılabilir."]),
        ("Sınır değer", ["Sınır değerin altında kalan teklifler için açıklama istenir.", "Sınır değer katsayısı (N) = 1,2 olarak uygulanır."]),
        ("Sözleşmenin uygulanmasına ilişkin hususlar", ["Bu iş için avans verilmeyecektir.", "Fiyat farkı hesaplanmayacaktır."])
    ];

    private static readonly (string Title, string[] Clauses)[] Contract =
    [
        ("Sözleşmenin tarafları", ["Bu sözleşme Örnek Belediyesi ile yüklenici arasında yapılmıştır."]),
        ("Sözleşmenin türü ve bedeli", ["Bu sözleşme birim fiyat sözleşmedir."]),
        ("İşe başlama ve bitirme tarihi", ["Yüklenici işi, yer tesliminden itibaren 240 (iki yüz kırk) gün içinde tamamlar."]),
        ("Ödeme yeri ve şartları", ["Hakediş raporu otuz gün içinde onaylanır ve on beş gün içinde ödenir."]),
        ("Avans verilmesi şartları", ["Bu iş için avans verilmeyecektir."]),
        ("Fiyat farkı ödenmesi", ["Bu işte fiyat farkı hesaplanacaktır."]),
        ("Alt yükleniciler", ["İdarenin onayı ile alt yüklenici çalıştırılabilir."]),
        ("Teminat süresi", ["Teminat süresi 12 ay olup geçici kabul tarihinden başlar."]),
        ("Gecikme halinde uygulanacak cezalar", ["Gecikilen her gün için sözleşme bedelinin % 0,06'sı oranında gecikme cezası uygulanır.", "Toplam ceza sözleşme bedelinin % 15'ini geçemez."])
    ];

    public static void Write(string directory)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        Directory.CreateDirectory(directory);
        Schedule().GeneratePdf(Path.Combine(directory, "teklif-cetveli.pdf"));
        Tender().GeneratePdf(Path.Combine(directory, "ihale-dokumani.pdf"));
        Offer(Path.Combine(directory, "teklif-hatali.xlsx"), withErrors: true);
        Offer(Path.Combine(directory, "teklif-dogru.xlsx"), withErrors: false);
    }

    private static Document Schedule() => Document.Create(document => document.Page(page =>
    {
        Setup(page, "BİRİM FİYAT TEKLİF CETVELİ");
        page.Content().PaddingTop(10).Table(table =>
        {
            table.ColumnsDefinition(c => { c.ConstantColumn(30); c.ConstantColumn(70); c.RelativeColumn(); c.ConstantColumn(42); c.ConstantColumn(52); c.ConstantColumn(65); c.ConstantColumn(65); });
            foreach (var title in new[] { "Sıra No", "İş Kalemi No", "İş Kaleminin Adı ve Kısa Açıklaması", "Birimi", "Miktarı", "Teklif Edilen Birim Fiyat", "Tutarı" })
                Box(table).Text(title).Bold();
            foreach (var l in Lines)
            {
                foreach (var text in new[] { l.No.ToString(), l.Code, l.Name, l.Unit, l.Quantity.ToString("#,##0.##", Turkish) }) Box(table).Text(text);
                Box(table); Box(table);
            }
            table.Cell().ColumnSpan(6).Border(0.7f).Padding(3).Text("Toplam Tutar (KDV Hariç)").Bold();
            Box(table);
        });
    }));

    private static Document Tender() => Document.Create(document =>
    {
        document.Page(page => { Setup(page, "İDARİ ŞARTNAME"); page.Content().Column(c => Articles(c, Specification)); });
        document.Page(page => { Setup(page, "SÖZLEŞME TASARISI"); page.Content().Column(c => Articles(c, Contract)); });
        document.Page(page =>
        {
            Setup(page, "BİRİM FİYAT TARİFLERİ");
            page.Content().Column(column =>
            {
                foreach (var t in Tariffs)
                {
                    column.Item().PaddingTop(8).Text($"{t.Code} - {t.Name}").Bold();
                    column.Item().Text($"1. {t.Body}");
                    column.Item().Text($"Ölçü: Projedeki boyutlar üzerinden {t.Unit} olarak hesaplanır.");
                }
            });
        });
    });

    private static void Articles(ColumnDescriptor column, (string Title, string[] Clauses)[] articles)
    {
        for (var i = 0; i < articles.Length; i++)
        {
            column.Item().PaddingTop(8).Text($"Madde {i + 1} - {articles[i].Title}").Bold();
            for (var j = 0; j < articles[i].Clauses.Length; j++) column.Item().Text($"{i + 1}.{j + 1}. {articles[i].Clauses[j]}");
        }
    }

    private static void Setup(PageDescriptor page, string title)
    {
        page.Size(PageSizes.A4);
        page.Margin(40);
        page.DefaultTextStyle(t => t.FontSize(9));
        page.Header().Column(c =>
        {
            c.Item().Text(title).FontSize(13).Bold();
            c.Item().Text("Örnek Mahalle Kreşi yapım işi — hayali ihale, yalnız tanıtım ve test içindir").FontColor(Colors.Grey.Darken1);
        });
        page.Footer().AlignCenter().Text(t => t.CurrentPageNumber());
    }

    private static IContainer Box(TableDescriptor table) => table.Cell().Border(0.7f).Padding(3);

    private static void Offer(string path, bool withErrors)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Created = workbook.Properties.Modified = new DateTime(2026, 1, 1);
        var sheet = workbook.AddWorksheet("Teklif");
        string[] headers = ["Sıra No", "Poz No", "İş Kaleminin Adı", "Birimi", "Miktarı", "Birim Fiyat", "Tutarı"];
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        var row = 2;
        decimal total = 0;
        foreach (var l in Lines)
        {
            var quantity = withErrors && l.No == 8 ? 1_840 : l.Quantity;           // iki hane yer değiştirmiş
            decimal? price = withErrors && l.No == 10 ? null : l.Price;             // fiyatı unutulmuş
            var amount = quantity * (price ?? 0) + (withErrors && l.No == 3 ? 9_000 : 0); // elle yazılmış tutar
            total += amount;
            sheet.Cell(row, 1).Value = l.No; sheet.Cell(row, 2).Value = l.Code; sheet.Cell(row, 3).Value = l.Name; sheet.Cell(row, 4).Value = l.Unit;
            sheet.Cell(row, 5).Value = quantity; sheet.Cell(row, 6).Value = price; sheet.Cell(row, 7).Value = amount;
            row++;
        }
        sheet.Cell(row, 3).Value = "TOPLAM";
        sheet.Cell(row, 7).Value = total;
        sheet.Columns(1, 7).AdjustToContents();
        workbook.SaveAs(path);
    }

    private static readonly System.Globalization.CultureInfo Turkish = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
}
