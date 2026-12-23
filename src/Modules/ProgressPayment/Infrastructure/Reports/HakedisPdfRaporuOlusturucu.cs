using Modules.ProgressPayment.Application.Abstractions.Services;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using static Modules.ProgressPayment.Infrastructure.Reports.HakedisRaporMetinleri;

namespace Modules.ProgressPayment.Infrastructure.Reports
{
    /// <summary>
    /// Hakediş raporunu PDF olarak üretir: 1. sayfa icmal (dikey A4), sonraki sayfalar yapılan işler
    /// listesi (yatay A4, tablo başlığı her sayfada tekrar eder). Excel raporuyla aynı içerik ve sırayı kullanır.
    /// </summary>
    internal sealed class HakedisPdfRaporuOlusturucu : IHakedisRaporuOlusturucu
    {
        private const string Lacivert = "#1F4E78";
        private const string AcikMavi = "#DDEBF7";
        private const string AcikSari = "#FFF2CC";
        private const string AcikKirmizi = "#FCE4E4";
        private const string Beyaz = "#FFFFFF";

        static HakedisPdfRaporuOlusturucu()
        {
            // QuestPDF Community lisansı: bireyler ve yıllık geliri 1M USD altındaki şirketler için ücretsiz.
            // Daha büyük bir şirkette ticari kullanımda Professional/Enterprise lisans gerekir.
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public RaporFormati Format => RaporFormati.Pdf;

        public RaporDosyasi Olustur(HakedisRaporVerisiDto veri)
        {
            var pdf = Document.Create(document =>
                {
                    document.Page(page =>
                    {
                        SayfaAyarlari(page, PageSizes.A4, veri);
                        page.Content().Element(c => IcmalIcerigi(c, veri));
                    });
                    document.Page(page =>
                    {
                        SayfaAyarlari(page, PageSizes.A4.Landscape(), veri);
                        page.Content().Element(c => YapilanIslerIcerigi(c, veri));
                    });
                    var ekTablolar = EkTablolar(veri).ToList();
                    if (ekTablolar.Count > 0)
                        document.Page(page =>
                        {
                            SayfaAyarlari(page, PageSizes.A4.Landscape(), veri);
                            page.Content().Column(col =>
                            {
                                col.Spacing(16);
                                foreach (var tablo in ekTablolar)
                                    col.Item().Element(c => EkTabloIcerigi(c, tablo));
                            });
                        });
                })
                .WithMetadata(new DocumentMetadata
                {
                    Title = $"{veri.SozlesmeNo} - {veri.Hakedis.DonemNo}. Hakediş",
                    Subject = veri.SozlesmeKonusu,
                    Creator = "HakedisTakip"
                })
                .GeneratePdf();

            return new RaporDosyasi(pdf, "application/pdf", DosyaAdi(veri, "pdf"));
        }

        private static void SayfaAyarlari(PageDescriptor page, PageSize boyut, HakedisRaporVerisiDto veri)
        {
            page.Size(boyut);
            page.Margin(1.5f, Unit.Centimetre);
            page.DefaultTextStyle(x => x.FontSize(9));

            page.Header().Element(c => UstBilgi(c, veri));
            page.Footer().PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text($"{veri.SozlesmeNo}  •  {veri.Hakedis.DonemNo}. Hakediş")
                    .FontSize(7).FontColor(Colors.Grey.Medium);
                row.RelativeItem().AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontSize(7).FontColor(Colors.Grey.Medium));
                    t.Span("Sayfa ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        }

        private static void UstBilgi(IContainer container, HakedisRaporVerisiDto veri)
        {
            var h = veri.Hakedis;
            container.PaddingBottom(10).Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(x =>
                    {
                        x.Item().Text(Baslik(h)).FontSize(16).Bold().FontColor(Lacivert);
                        x.Item().Text($"{veri.ProjeAdi}  •  {veri.TaseronUnvani}").FontColor(Colors.Grey.Darken1);
                    });
                    row.ConstantItem(180).Column(x =>
                    {
                        x.Item().AlignRight().Text($"{h.DonemNo}. Hakediş").FontSize(12).Bold();
                        x.Item().AlignRight().Text(Donem(h));
                    });
                });

                if (h.Durum != HakedisDurumu.Onaylandi)
                {
                    col.Item().PaddingTop(4).Background(AcikKirmizi).Padding(4).AlignCenter()
                        .Text(TaslakUyarisi).Bold().FontColor(Colors.Red.Darken2);
                }

                col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Lacivert);
            });
        }

        // ---------------------------------------------------------------- 1. sayfa: icmal

        private static void IcmalIcerigi(IContainer container, HakedisRaporVerisiDto veri)
        {
            container.Column(col =>
            {
                col.Spacing(14);

                col.Item().Column(bolum =>
                {
                    bolum.Item().Element(c => BolumBasligi(c, "GENEL BİLGİLER"));
                    bolum.Item().Table(t =>
                    {
                        t.ColumnsDefinition(d =>
                        {
                            d.ConstantColumn(150);
                            d.RelativeColumn();
                        });
                        foreach (var (etiket, deger) in GenelBilgiler(veri))
                        {
                            t.Cell().Element(c => Hucre(c)).Text(etiket).Bold();
                            t.Cell().Element(c => Hucre(c)).Text(deger);
                        }
                    });
                });

                col.Item().Column(bolum =>
                {
                    bolum.Item().Element(c => BolumBasligi(c, "HAKEDİŞ İCMALİ"));
                    bolum.Item().Table(t =>
                    {
                        t.ColumnsDefinition(d =>
                        {
                            d.ConstantColumn(30);
                            d.RelativeColumn();
                            d.ConstantColumn(130);
                        });
                        foreach (var satir in IcmalSatirlari(veri))
                        {
                            var zemin = satir.Vurgulu ? AcikMavi : Beyaz;
                            t.Cell().Element(c => Hucre(c, zemin)).AlignCenter().Text(satir.Kod);
                            var aciklama = t.Cell().Element(c => Hucre(c, zemin)).Text(satir.Aciklama);
                            var tutar = t.Cell().Element(c => Hucre(c, zemin)).AlignRight().Text(Para(satir.Tutar));
                            if (satir.Vurgulu)
                            {
                                aciklama.Bold();
                                tutar.Bold();
                            }
                            if (satir.Bilgi)
                            {
                                aciklama.Italic().FontColor(Colors.Grey.Darken1);
                                tutar.Italic().FontColor(Colors.Grey.Darken1);
                            }
                        }
                    });
                    foreach (var not in Notlar(veri))
                        bolum.Item().PaddingTop(3).Text("• " + not).FontSize(7).FontColor(Colors.Grey.Darken2);
                });

                col.Item().PaddingTop(24).ShowEntire().Row(row =>
                {
                    foreach (var (rol, unvan) in Imzalar)
                    {
                        row.RelativeItem().PaddingHorizontal(12).Column(x =>
                        {
                            x.Item().AlignCenter().Text(rol).Bold();
                            x.Item().AlignCenter().Text(unvan).FontSize(8).FontColor(Colors.Grey.Darken1);
                            x.Item().Height(45);
                            x.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);
                            x.Item().AlignCenter().Text("Ad Soyad / İmza / Tarih").Italic().FontSize(7).FontColor(Colors.Grey.Medium);
                        });
                    }
                });
            });
        }

        // ---------------------------------------------------------------- 2. sayfa: yapılan işler

        private static void YapilanIslerIcerigi(IContainer container, HakedisRaporVerisiDto veri)
        {
            var h = veri.Hakedis;
            container.Column(col =>
            {
                col.Item().PaddingBottom(6).Text("YAPILAN İŞLER LİSTESİ").FontSize(12).Bold().FontColor(Lacivert);

                col.Item().DefaultTextStyle(x => x.FontSize(7.5f)).Table(t =>
                {
                    t.ColumnsDefinition(d =>
                    {
                        d.ConstantColumn(22);   // Sıra
                        d.ConstantColumn(52);   // Poz No
                        d.RelativeColumn(3);    // İş Tanımı
                        d.ConstantColumn(30);   // Birim
                        d.RelativeColumn(1.1f); // Birim Fiyat
                        d.RelativeColumn();     // Sözleşme Miktarı
                        d.RelativeColumn();     // Miktar: Önceki
                        d.RelativeColumn();     // Miktar: Bu Dönem
                        d.RelativeColumn();     // Miktar: Toplam
                        d.RelativeColumn(1.3f); // Tutar: Önceki
                        d.RelativeColumn(1.3f); // Tutar: Bu Dönem
                        d.RelativeColumn(1.3f); // Tutar: Toplam
                        d.ConstantColumn(58);   // Gerçekleşme
                    });

                    // Başlık, tablo sayfaya sığmazsa her sayfada otomatik tekrarlanır.
                    t.Header(b =>
                    {
                        foreach (var metin in new[] { "Sıra", "Poz No", "İş Tanımı", "Birim", "Birim Fiyat (₺)", "Sözleşme Miktarı" })
                            b.Cell().RowSpan(2).Element(BaslikHucresi).Text(metin);
                        b.Cell().ColumnSpan(3).Element(BaslikHucresi).Text("Gerçekleşen Miktar");
                        b.Cell().ColumnSpan(3).Element(BaslikHucresi).Text("Tutar (₺)");
                        b.Cell().RowSpan(2).Element(BaslikHucresi).Text("Gerçekleşme");
                        for (var i = 0; i < 2; i++)
                            foreach (var alt in new[] { "Önceki", "Bu Dönem", "Toplam" })
                                b.Cell().Element(BaslikHucresi).Text(alt);
                    });

                    var sira = 1;
                    foreach (var k in h.Kalemler.OrderBy(k => k.PozNo, StringComparer.Create(Tr, false)))
                    {
                        t.Cell().Element(c => Hucre(c)).AlignCenter().Text((sira++).ToString());
                        t.Cell().Element(c => Hucre(c)).Text(k.PozNo);
                        t.Cell().Element(c => Hucre(c)).Text(k.Tanim);
                        t.Cell().Element(c => Hucre(c)).AlignCenter().Text(k.Birim);
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text(Sayi(k.BirimFiyat));
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text(Miktar(k.SozlesmeMiktari));
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text(Miktar(k.OncekiKumulatifMiktar));
                        t.Cell().Element(c => Hucre(c, AcikSari)).AlignRight().Text(Miktar(k.BuDonemMiktari));
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text(Miktar(k.KumulatifMiktar));
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text(Sayi(k.OncekiTutar));
                        t.Cell().Element(c => Hucre(c, AcikSari)).AlignRight().Text(Sayi(k.BuDonemTutari));
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text(Sayi(k.KumulatifTutar));
                        t.Cell().Element(c => Hucre(c)).AlignRight().Text("%" + k.GerceklesmeYuzdesi.ToString("0.##", Tr));
                    }

                    t.Cell().ColumnSpan(9).Element(c => Hucre(c, AcikMavi)).AlignRight().Text("TOPLAM").Bold();
                    t.Cell().Element(c => Hucre(c, AcikMavi)).AlignRight().Text(Sayi(h.Kalemler.Sum(k => k.OncekiTutar))).Bold();
                    t.Cell().Element(c => Hucre(c, AcikMavi)).AlignRight().Text(Sayi(h.Kalemler.Sum(k => k.BuDonemTutari))).Bold();
                    t.Cell().Element(c => Hucre(c, AcikMavi)).AlignRight().Text(Sayi(h.Kalemler.Sum(k => k.KumulatifTutar))).Bold();
                    t.Cell().Element(c => Hucre(c, AcikMavi)).AlignRight()
                        .Text("%" + veri.ParasalGerceklesmeYuzdesi.ToString("0.##", Tr)).Bold();
                });
            });
        }

        // ---------------------------------------------------------------- Metraj, fiyat farkı, onay

        private static void EkTabloIcerigi(IContainer container, EkTablo tablo) => container.Column(col =>
        {
            col.Item().PaddingBottom(6).Text(tablo.Baslik.ToUpper(Tr)).FontSize(12).Bold().FontColor(Lacivert);
            col.Item().DefaultTextStyle(x => x.FontSize(7.5f)).Table(t =>
            {
                t.ColumnsDefinition(d =>
                {
                    foreach (var sutun in tablo.Sutunlar) d.RelativeColumn(sutun.Genislik);
                });
                t.Header(b =>
                {
                    foreach (var sutun in tablo.Sutunlar) b.Cell().Element(BaslikHucresi).Text(sutun.Baslik);
                });
                foreach (var satir in tablo.Satirlar)
                    for (var i = 0; i < satir.Length; i++)
                    {
                        var hucre = t.Cell().Element(c => Hucre(c));
                        if (satir[i] is decimal sayi)
                            hucre.AlignRight().Text(tablo.Sutunlar[i].Tur switch
                            {
                                Reports.Hucre.Para => Sayi(sayi),
                                Reports.Hucre.Katsayi => sayi.ToString("0.000000", Tr),
                                _ => sayi.ToString("#,##0.####", Tr)
                            });
                        else
                            hucre.Text(satir[i] as string ?? "");
                    }
            });
        });

        // ---------------------------------------------------------------- Yardımcılar

        private static void BolumBasligi(IContainer container, string metin) =>
            container.Background(Lacivert).PaddingVertical(3).PaddingHorizontal(5)
                .Text(metin).Bold().FontColor(Colors.White);

        private static IContainer Hucre(IContainer container, string? zemin = null) =>
            container.Border(0.5f).BorderColor(Colors.Grey.Lighten1)
                .Background(zemin ?? Beyaz)
                .PaddingVertical(3).PaddingHorizontal(4);

        private static IContainer BaslikHucresi(IContainer container) =>
            container.Border(0.5f).BorderColor(Colors.White).Background(Lacivert)
                .Padding(3).AlignCenter().AlignMiddle()
                .DefaultTextStyle(x => x.FontColor(Colors.White).Bold());
    }
}
