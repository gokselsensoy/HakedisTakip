using Application.Features.Hakedisler.DTOs;
using Domain.Enums;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Infrastructure.Reports
{
    /// <summary>Excel ve PDF raporlarının ortak kullandığı Türkçe metinler ve biçimlendirme.</summary>
    internal static partial class HakedisRaporMetinleri
    {
        public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public const string Baslik = "HAKEDİŞ RAPORU";
        public const string TaslakUyarisi = "TASLAK — Bu hakediş henüz onaylanmamıştır, ödeme belgesi olarak kullanılamaz.";

        /// <summary>Raporun altındaki imza blokları (taşeron düzenler, şantiye kontrol eder, proje müdürü onaylar).</summary>
        public static readonly (string Rol, string Unvan)[] Imzalar =
        {
            ("Düzenleyen", "Taşeron Yetkilisi"),
            ("Kontrol Eden", "Şantiye Şefi / Kontrol Mühendisi"),
            ("Onaylayan", "Proje Müdürü")
        };

        public static string Durum(HakedisDurumu durum) => durum switch
        {
            HakedisDurumu.Taslak => "Taslak",
            HakedisDurumu.Onayda => "Onay Bekliyor",
            HakedisDurumu.Onaylandi => "Onaylandı",
            _ => durum.ToString()
        };

        public static string KesintiTuru(HakedisKesintiTuru tur) => tur switch
        {
            HakedisKesintiTuru.Ceza => "Ceza",
            HakedisKesintiTuru.MalzemeMahsubu => "Malzeme Mahsubu",
            HakedisKesintiTuru.AvansMahsubu => "Avans Mahsubu",
            HakedisKesintiTuru.GiderMahsubu => "Gider Mahsubu",
            _ => "Diğer"
        };

        public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
        public static string Sayi(decimal tutar) => tutar.ToString("N2", Tr);
        public static string Miktar(decimal miktar) => miktar.ToString("#,##0.###", Tr);
        public static string Yuzde(decimal oran) => "%" + (oran * 100).ToString("0.##", Tr);   // 0,20 -> %20
        public static string Tarih(DateOnly tarih) => tarih.ToString("dd.MM.yyyy", Tr);
        public static string Tarih(DateTime tarih) => tarih.ToString("dd.MM.yyyy", Tr);
        public static string Donem(HakedisDto h) => $"{Tarih(h.DonemBaslangic)} – {Tarih(h.DonemBitis)}";

        /// <summary>Raporun başındaki genel bilgiler (etiket, değer).</summary>
        public static IEnumerable<(string Etiket, string Deger)> GenelBilgiler(HakedisRaporVerisiDto veri)
        {
            var h = veri.Hakedis;
            var durum = Durum(h.Durum) + (h.OnaylanmaTarihi is { } onay ? $" ({Tarih(onay)})" : "");

            yield return ("Proje", $"{veri.ProjeAdi} ({veri.ProjeKodu})");
            if (!string.IsNullOrWhiteSpace(veri.ProjeKonumu))
                yield return ("Proje konumu", veri.ProjeKonumu);
            yield return ("Taşeron", veri.TaseronUnvani);
            yield return ("Vergi no", veri.TaseronVergiNo);
            yield return ("Sözleşme no / tarihi", $"{veri.SozlesmeNo} / {Tarih(veri.SozlesmeTarihi)}");
            yield return ("Sözleşme konusu", veri.SozlesmeKonusu);
            yield return ("Sözleşme bedeli (KDV hariç)", Para(veri.SozlesmeBedeli));
            yield return ("Hakediş no / dönemi", $"{h.DonemNo} / {Donem(h)}");
            yield return ("Durum", durum);
            yield return ("Parasal gerçekleşme", "%" + veri.ParasalGerceklesmeYuzdesi.ToString("0.##", Tr));
        }

        /// <summary>
        /// İcmal satırları; Excel ve PDF aynı sırayı ve etiketleri kullanır. Kesintiler (E, F, G) hakediş
        /// icmallerindeki alışkanlığa uygun olarak pozitif yazılır; çıkarma işlemi H satırındaki formülde belirtilir.
        /// </summary>
        public static IReadOnlyList<IcmalSatiri> IcmalSatirlari(HakedisRaporVerisiDto veri)
        {
            var o = veri.Hakedis.Ozet;
            var satirlar = new List<IcmalSatiri>
            {
                new("A", "Kümülatif iş tutarı (bu hakediş dahil)", o.KumulatifIsTutari),
                new("B", "Önceki hakedişlerin iş tutarı", veri.OncekiIsTutari),
                new("C", "Bu hakediş iş tutarı (A − B)", o.BuDonemIsTutari, Vurgulu: true),
                new("D", $"KDV ({Yuzde(o.KdvOrani)})", o.KdvTutari),
                new("E", $"KDV tevkifatı (KDV × {Yuzde(o.KdvTevkifatOrani)})", o.KdvTevkifatTutari),
                new("F", $"Teminat kesintisi ({Yuzde(o.TeminatOrani)})", o.TeminatKesintisi)
            };

            var kesintiler = veri.Hakedis.Kesintiler;
            for (var i = 0; i < kesintiler.Count; i++)
            {
                var kod = kesintiler.Count == 1 ? "G" : $"G{i + 1}";
                satirlar.Add(new(kod, $"{KesintiTuru(kesintiler[i].Tur)}: {kesintiler[i].Aciklama}", kesintiler[i].Tutar));
            }

            var formul = kesintiler.Count > 0 ? "C + D − E − F − G" : "C + D − E − F";
            satirlar.Add(new("H", $"NET ÖDENECEK TUTAR ({formul})", o.NetOdenecekTutar, Vurgulu: true));
            return satirlar;
        }

        public static string DosyaAdi(HakedisRaporVerisiDto veri, string uzanti)
        {
            // "S-2025/014" gibi numaralardaki dosya adında geçersiz karakterleri temizle.
            var sozlesmeNo = GecersizKarakterler().Replace(veri.SozlesmeNo, "-");
            return $"Hakedis_{sozlesmeNo}_No{veri.Hakedis.DonemNo:00}.{uzanti}";
        }

        [GeneratedRegex(@"[^A-Za-z0-9_\-]")]
        private static partial Regex GecersizKarakterler();
    }

    internal record IcmalSatiri(string Kod, string Aciklama, decimal Tutar, bool Vurgulu = false);
}
