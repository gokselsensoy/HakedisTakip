using Modules.ProgressPayment.Application.Abstractions.Services;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using ClosedXML.Excel;
using Modules.ProgressPayment.Domain.Enums;
using static Modules.ProgressPayment.Infrastructure.Reports.HakedisRaporMetinleri;

namespace Modules.ProgressPayment.Infrastructure.Reports
{
    /// <summary>
    /// Hakediş raporunu Excel dosyası olarak üretir: "İcmal" (genel bilgiler, tutar özeti, imzalar),
    /// "Yapılan İşler" (poz bazında miktar/tutar listesi) ve varsa metraj, fiyat farkı, onay sayfaları.
    /// Tutarlar formül değil değer olarak yazılır: her rakam domain'deki tek hesaplama kuralından gelir.
    /// </summary>
    internal sealed class HakedisExcelRaporuOlusturucu : IHakedisRaporuOlusturucu
    {
        private const string ParaFormati = "#,##0.00 \"₺\"";
        private const string MiktarFormati = "#,##0.00";
        private const string YuzdeFormati = "0.00%";

        private static readonly XLColor Lacivert = XLColor.FromHtml("#1F4E78");
        private static readonly XLColor AcikMavi = XLColor.FromHtml("#DDEBF7");
        private static readonly XLColor AcikSari = XLColor.FromHtml("#FFF2CC");
        private static readonly XLColor AcikKirmizi = XLColor.FromHtml("#FCE4E4");

        public RaporFormati Format => RaporFormati.Excel;

        public RaporDosyasi Olustur(HakedisRaporVerisiDto veri)
        {
            using var workbook = new XLWorkbook();
            workbook.Style.Font.FontName = "Calibri";
            workbook.Style.Font.FontSize = 10;

            IcmalSayfasi(workbook.AddWorksheet("İcmal"), veri);
            YapilanIslerSayfasi(workbook.AddWorksheet("Yapılan İşler"), veri);
            foreach (var tablo in EkTablolar(veri))
                EkTabloSayfasi(workbook.AddWorksheet(tablo.Baslik), tablo, veri);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return new RaporDosyasi(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                DosyaAdi(veri, "xlsx"));
        }

        // ---------------------------------------------------------------- İcmal

        private static void IcmalSayfasi(IXLWorksheet ws, HakedisRaporVerisiDto veri)
        {
            var h = veri.Hakedis;
            ws.Column(1).Width = 6;
            ws.Column(2).Width = 40;
            ws.Column(3).Width = 28;
            ws.Column(4).Width = 28;

            var r = 1;
            var baslik = ws.Range(r, 1, r, 4).Merge();
            baslik.Value = Baslik(h);
            baslik.Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(Lacivert)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            r++;

            var altBaslik = ws.Range(r, 1, r, 4).Merge();
            altBaslik.Value = $"{h.DonemNo}. Hakediş  •  {Donem(h)}";
            altBaslik.Style.Font.SetFontSize(11).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            r++;

            if (h.Durum != HakedisDurumu.Onaylandi)
            {
                var uyari = ws.Range(r, 1, r, 4).Merge();
                uyari.Value = TaslakUyarisi;
                uyari.Style.Font.SetBold().Font.SetFontColor(XLColor.DarkRed)
                    .Fill.SetBackgroundColor(AcikKirmizi)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                r++;
            }

            r++;
            r = BolumBasligi(ws, r, "GENEL BİLGİLER");
            var bilgiBaslangic = r;
            foreach (var (etiket, deger) in GenelBilgiler(veri))
            {
                ws.Cell(r, 2).Value = etiket;
                ws.Cell(r, 2).Style.Font.SetBold();
                var hucre = ws.Range(r, 3, r, 4).Merge();
                hucre.Value = deger;
                hucre.Style.Alignment.SetWrapText().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
                r++;
            }
            Kenarlik(ws.Range(bilgiBaslangic, 1, r - 1, 4));

            r++;
            r = BolumBasligi(ws, r, "HAKEDİŞ İCMALİ");
            var icmalBaslangic = r;
            foreach (var satir in IcmalSatirlari(veri))
            {
                ws.Cell(r, 1).Value = satir.Kod;
                ws.Cell(r, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                ws.Range(r, 2, r, 3).Merge().Value = satir.Aciklama;
                ws.Cell(r, 4).Value = satir.Tutar;
                ws.Cell(r, 4).Style.NumberFormat.Format = ParaFormati;

                if (satir.Vurgulu)
                    ws.Range(r, 1, r, 4).Style.Font.SetBold().Fill.SetBackgroundColor(AcikMavi);
                if (satir.Bilgi)
                    ws.Range(r, 1, r, 4).Style.Font.SetItalic().Font.SetFontColor(XLColor.Gray);
                r++;
            }
            Kenarlik(ws.Range(icmalBaslangic, 1, r - 1, 4));

            r++;
            foreach (var not in Notlar(veri))
            {
                var hucre = ws.Range(r, 1, r, 4).Merge();
                hucre.Value = "• " + not;
                hucre.Style.Alignment.SetWrapText().Font.SetFontSize(8).Font.SetFontColor(XLColor.DimGray);
                ws.Row(r).Height = 24;
                r++;
            }

            // İmza blokları: B, C, D sütunları
            r += 2;
            for (var i = 0; i < Imzalar.Length; i++)
            {
                var sutun = 2 + i;
                ws.Cell(r, sutun).Value = Imzalar[i].Rol;
                ws.Cell(r, sutun).Style.Font.SetBold();
                ws.Cell(r + 1, sutun).Value = Imzalar[i].Unvan;
                ws.Cell(r + 4, sutun).Value = "Ad Soyad / İmza / Tarih";
                ws.Cell(r + 4, sutun).Style.Font.SetItalic().Font.SetFontColor(XLColor.Gray)
                    .Border.SetTopBorder(XLBorderStyleValues.Thin);
                ws.Range(r, sutun, r + 4, sutun).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            }
            r += 4;

            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.PageOrientation = XLPageOrientation.Portrait;
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.PrintAreas.Add(1, 1, r, 4);
        }

        // ---------------------------------------------------------------- Yapılan İşler

        private static void YapilanIslerSayfasi(IXLWorksheet ws, HakedisRaporVerisiDto veri)
        {
            const int sutunSayisi = 13;
            var h = veri.Hakedis;
            double[] genislikler = { 5, 12, 40, 7, 13, 12, 12, 12, 12, 15, 15, 15, 11 };
            for (var i = 0; i < genislikler.Length; i++)
                ws.Column(i + 1).Width = genislikler[i];

            var baslik = ws.Range(1, 1, 1, sutunSayisi).Merge();
            baslik.Value = $"YAPILAN İŞLER LİSTESİ  •  {h.DonemNo}. Hakediş ({Donem(h)})";
            baslik.Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Lacivert);

            ws.Range(2, 1, 2, sutunSayisi).Merge().Value =
                $"{veri.ProjeAdi}  •  {veri.TaseronUnvani}  •  Sözleşme {veri.SozlesmeNo}";

            // İki satırlı tablo başlığı (4-5. satırlar)
            const int b1 = 4, b2 = 5;
            void DikeyBaslik(int sutun, string metin) => ws.Range(b1, sutun, b2, sutun).Merge().Value = metin;
            DikeyBaslik(1, "Sıra");
            DikeyBaslik(2, "Poz No");
            DikeyBaslik(3, "İş Tanımı");
            DikeyBaslik(4, "Birim");
            DikeyBaslik(5, "Birim Fiyat");
            DikeyBaslik(6, "Sözleşme Miktarı");
            ws.Range(b1, 7, b1, 9).Merge().Value = "Gerçekleşen Miktar";
            ws.Range(b1, 10, b1, 12).Merge().Value = "Tutar";
            DikeyBaslik(13, "Gerçekleşme");
            string[] altBasliklar = { "Önceki", "Bu Dönem", "Toplam" };
            for (var i = 0; i < 3; i++)
            {
                ws.Cell(b2, 7 + i).Value = altBasliklar[i];
                ws.Cell(b2, 10 + i).Value = altBasliklar[i];
            }

            var basliklar = ws.Range(b1, 1, b2, sutunSayisi);
            basliklar.Style.Font.SetBold().Font.SetFontColor(XLColor.White)
                .Fill.SetBackgroundColor(Lacivert)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
                .Alignment.SetWrapText();

            // Kalemler
            var r = b2 + 1;
            var ilkSatir = r;
            var sira = 1;
            foreach (var k in h.Kalemler.OrderBy(k => k.PozNo, StringComparer.Create(Tr, false)))
            {
                ws.Cell(r, 1).Value = sira++;
                ws.Cell(r, 2).Value = k.PozNo;
                ws.Cell(r, 3).Value = k.Tanim;
                ws.Cell(r, 4).Value = k.Birim;
                ws.Cell(r, 5).Value = k.BirimFiyat;
                ws.Cell(r, 6).Value = k.SozlesmeMiktari;
                ws.Cell(r, 7).Value = k.OncekiKumulatifMiktar;
                ws.Cell(r, 8).Value = k.BuDonemMiktari;
                ws.Cell(r, 9).Value = k.KumulatifMiktar;
                ws.Cell(r, 10).Value = k.OncekiTutar;
                ws.Cell(r, 11).Value = k.BuDonemTutari;
                ws.Cell(r, 12).Value = k.KumulatifTutar;
                ws.Cell(r, 13).Value = k.GerceklesmeYuzdesi / 100;
                r++;
            }
            var sonSatir = r - 1;

            if (sonSatir >= ilkSatir)
            {
                ws.Range(ilkSatir, 3, sonSatir, 3).Style.Alignment.SetWrapText();
                ws.Range(ilkSatir, 1, sonSatir, 2).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                ws.Range(ilkSatir, 4, sonSatir, 4).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                ws.Range(ilkSatir, 5, sonSatir, 5).Style.NumberFormat.Format = ParaFormati;
                ws.Range(ilkSatir, 6, sonSatir, 9).Style.NumberFormat.Format = MiktarFormati;
                ws.Range(ilkSatir, 10, sonSatir, 12).Style.NumberFormat.Format = ParaFormati;
                ws.Range(ilkSatir, 13, sonSatir, 13).Style.NumberFormat.Format = YuzdeFormati;

                // Bu dönem sütunlarını vurgula: hakedişi kontrol eden kişinin baktığı asıl yer burası.
                ws.Range(ilkSatir, 8, sonSatir, 8).Style.Fill.SetBackgroundColor(AcikSari);
                ws.Range(ilkSatir, 11, sonSatir, 11).Style.Fill.SetBackgroundColor(AcikSari);
            }

            // Toplam satırı
            var toplamEtiketi = ws.Range(r, 1, r, 9).Merge();
            toplamEtiketi.Value = "TOPLAM";
            toplamEtiketi.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
            ws.Cell(r, 10).Value = h.Kalemler.Sum(k => k.OncekiTutar);
            ws.Cell(r, 11).Value = h.Kalemler.Sum(k => k.BuDonemTutari);
            ws.Cell(r, 12).Value = h.Kalemler.Sum(k => k.KumulatifTutar);
            ws.Cell(r, 13).Value = veri.ParasalGerceklesmeYuzdesi / 100;
            ws.Range(r, 10, r, 12).Style.NumberFormat.Format = ParaFormati;
            ws.Cell(r, 13).Style.NumberFormat.Format = YuzdeFormati;
            ws.Range(r, 1, r, sutunSayisi).Style.Font.SetBold().Fill.SetBackgroundColor(AcikMavi);

            Kenarlik(ws.Range(b1, 1, r, sutunSayisi));

            ws.SheetView.Freeze(b2, 3);
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.SetRowsToRepeatAtTop(b1, b2);
            var altBilgi = ws.PageSetup.Footer.Center;
            altBilgi.AddText("Sayfa ");
            altBilgi.AddText(XLHFPredefinedText.PageNumber, XLHFOccurrence.AllPages);
            altBilgi.AddText(" / ");
            altBilgi.AddText(XLHFPredefinedText.NumberOfPages, XLHFOccurrence.AllPages);
        }

        // ---------------------------------------------------------------- Metraj, fiyat farkı, onay

        private static void EkTabloSayfasi(IXLWorksheet ws, EkTablo tablo, HakedisRaporVerisiDto veri)
        {
            var sutunSayisi = tablo.Sutunlar.Count;
            var baslik = ws.Range(1, 1, 1, sutunSayisi).Merge();
            baslik.Value = $"{tablo.Baslik.ToUpper(Tr)}  •  {veri.SozlesmeNo}  •  {veri.Hakedis.DonemNo}. Hakediş";
            baslik.Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Lacivert);

            for (var i = 0; i < sutunSayisi; i++)
            {
                var sutun = tablo.Sutunlar[i];
                ws.Column(i + 1).Width = sutun.Genislik;
                ws.Cell(3, i + 1).Value = sutun.Baslik;
                for (var r = 0; r < tablo.Satirlar.Count; r++)
                {
                    var hucre = ws.Cell(4 + r, i + 1);
                    if (tablo.Satirlar[r][i] is decimal sayi) hucre.Value = sayi;
                    else hucre.Value = tablo.Satirlar[r][i] as string ?? "";
                    hucre.Style.NumberFormat.Format = sutun.Tur switch
                    {
                        Hucre.Para => ParaFormati,
                        Hucre.Miktar => "#,##0.00##",
                        Hucre.Katsayi => "0.000000",
                        _ => "@"
                    };
                    hucre.Style.Alignment.SetWrapText();
                }
            }
            ws.Range(3, 1, 3, sutunSayisi).Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Lacivert);
            Kenarlik(ws.Range(3, 1, 3 + tablo.Satirlar.Count, sutunSayisi));
            ws.SheetView.FreezeRows(3);
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.SetRowsToRepeatAtTop(3, 3);
        }

        // ---------------------------------------------------------------- Yardımcılar

        private static int BolumBasligi(IXLWorksheet ws, int r, string metin)
        {
            var range = ws.Range(r, 1, r, 4).Merge();
            range.Value = metin;
            range.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Lacivert);
            return r + 1;
        }

        private static void Kenarlik(IXLRange range) =>
            range.Style.Border.SetOutsideBorder(XLBorderStyleValues.Medium)
                .Border.SetInsideBorder(XLBorderStyleValues.Thin);
    }
}
