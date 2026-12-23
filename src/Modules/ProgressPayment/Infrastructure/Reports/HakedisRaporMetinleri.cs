using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.Enums;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Modules.ProgressPayment.Infrastructure.Reports
{
    /// <summary>Excel ve PDF raporlarının ortak kullandığı Türkçe metinler ve biçimlendirme.</summary>
    internal static partial class HakedisRaporMetinleri
    {
        public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public static string Baslik(HakedisDto h) => h.Kesin ? "KESİN HAKEDİŞ RAPORU" : "HAKEDİŞ RAPORU";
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
            HakedisKesintiTuru.SgkBorcuMahsubu => "SGK Borcu Mahsubu",
            HakedisKesintiTuru.VergiBorcuMahsubu => "Vergi Borcu Mahsubu",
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
            yield return ("Hesap türü", HesapModu(h.Profil));
            yield return ("Hakediş no / dönemi", $"{h.DonemNo} / {Donem(h)}");
            yield return ("Durum", durum);
            yield return ("Parasal gerçekleşme", "%" + veri.ParasalGerceklesmeYuzdesi.ToString("0.##", Tr));
        }

        /// <summary>
        /// İcmal satırları; Excel ve PDF, ekranla aynı sırayı ve etiketleri kullanır. Satırlar domain'deki
        /// HakedisHesaplayici'den gelir, raporda hiçbir tutar yeniden hesaplanmaz. Kesintiler pozitif yazılır.
        /// </summary>
        public static IReadOnlyList<IcmalSatiri> IcmalSatirlari(HakedisRaporVerisiDto veri) =>
            veri.Hakedis.Icmal.Satirlar
                .Select(x => new IcmalSatiri(x.Kod, x.Aciklama, x.Tutar,
                    Vurgulu: x.Tur is IcmalSatirTuru.AraToplam or IcmalSatirTuru.Sonuc,
                    Bilgi: x.Tur == IcmalSatirTuru.Bilgi))
                .ToList();

        /// <summary>İcmalin altına yazılan notlar (uyarılar + kuralların kaynağı).</summary>
        public static IEnumerable<string> Notlar(HakedisRaporVerisiDto veri)
        {
            foreach (var u in veri.Hakedis.Icmal.Uyarilar)
                yield return u;
            yield return "Hesap kuralları ikincil kaynaklara dayanır (docs/hesap-kurallari.md); resmi kullanımdan önce mali müşavir teyidi gerekir.";
        }

        /// <summary>
        /// Yapılan işler listesinden sonra gelen tablolar: metraj cetveli, fiyat farkı ve onay geçmişi.
        /// Excel her birini ayrı sayfa, PDF ayrı bölüm yapar; verisi olmayan tablo rapora girmez.
        /// </summary>
        public static IEnumerable<EkTablo> EkTablolar(HakedisRaporVerisiDto veri)
        {
            var h = veri.Hakedis;
            if (h.MetrajSatirlari.Count > 0)
            {
                var kalemler = h.Kalemler.ToDictionary(k => k.Id);
                yield return new EkTablo("Metraj Cetveli",
                    [new("Poz No", 14), new("Açıklama", 44), new("Adet", 10, Hucre.Miktar), new("En", 10, Hucre.Miktar), new("Boy", 10, Hucre.Miktar),
                        new("Yükseklik", 10, Hucre.Miktar), new("Miktar", 13, Hucre.Miktar), new("Birim", 8), new("Kaynak", 24)],
                    h.MetrajSatirlari
                        .OrderBy(m => kalemler[m.HakedisKalemiId].PozNo, StringComparer.Create(Tr, false)).ThenBy(m => m.Sira)
                        .Select(m => new object?[]
                        {
                            kalemler[m.HakedisKalemiId].PozNo, m.Minha ? $"{m.Aciklama} (minha)" : m.Aciklama, m.Adet, m.En, m.Boy, m.Yukseklik, m.Miktar,
                            kalemler[m.HakedisKalemiId].Birim, m.Kaynak == MetrajKaynagi.Elle ? "Elle" : $"{(m.Kaynak == MetrajKaynagi.Ifc ? "IFC" : "Excel")} {m.KaynakRef}".Trim()
                        }).ToList());
            }
            if (h.FiyatFarklari.Count > 0)
                yield return new EkTablo("Fiyat Farkı",
                    [new("Tür", 26), new("Hakediş", 9), new("İş programı ayı", 14), new("Endeks ayı", 12), new("İş tutarı", 18, Hucre.Para),
                        new("Düşülen avans", 18, Hucre.Para), new("Pn", 12, Hucre.Katsayi), new("Fiyat farkı", 18, Hucre.Para)],
                    [.. h.FiyatFarklari.Select(f => new object?[]
                        {
                            FiyatFarkiTuru(f.Tur), f.KaynakDonemNo.ToString(Tr), Ay(f.PlanAyi), Ay(f.EndeksAyi), f.IsTutari, f.DusulenAvans, f.Pn, f.Tutar
                        }),
                        ["TOPLAM", null, null, null, null, null, null, h.FiyatFarklari.Sum(f => f.Tutar)]]);
            if (h.OnayKayitlari.Count > 0)
                yield return new EkTablo("Onay Geçmişi",
                    [new("Tarih", 18), new("İşlem", 20), new("Aşama", 16), new("Kullanıcı", 28), new("Not", 44)],
                    h.OnayKayitlari.OrderBy(o => o.Sira).Select(o => new object?[]
                    {
                        o.Tarih.ToString("dd.MM.yyyy HH:mm 'UTC'", Tr), Islem(o.Islem), o.Asama is { } a ? Asama(a) : null, o.KullaniciAdi, o.Not
                    }).ToList());
        }

        private static string Ay(DateOnly ay) => ay.ToString("MM.yyyy", Tr);

        private static string FiyatFarkiTuru(FiyatFarkiSatirTuru tur) => tur switch
        {
            FiyatFarkiSatirTuru.Gecici => "Bu dönem (geçici endeks)",
            FiyatFarkiSatirTuru.SonradanHesaplanan => "Önceki dönem farkı",
            FiyatFarkiSatirTuru.GeciciMahsubu => "Geçici fark mahsubu",
            _ => "Bu dönem"
        };

        private static string Islem(OnayIslemi islem) => islem switch
        {
            OnayIslemi.OnayaGonderildi => "Onaya gönderildi",
            OnayIslemi.Onaylandi => "Onaylandı",
            _ => "Reddedildi"
        };

        private static string Asama(OnayAsamasi asama) => asama switch
        {
            OnayAsamasi.TeknikOfis => "Teknik ofis",
            OnayAsamasi.ProjeMuduru => "Proje müdürü",
            _ => asama.ToString()
        };

        public static string HesapModu(HesapProfiliDto p) => p.Mod switch
        {
            Domain.Enums.HesapModu.Kamu => "Kamu yapım işi",
            _ => p.AliciTuru == AliciTuru.BelirlenmisAlici ? "Özel (alıcı: belirlenmiş alıcı)" : "Özel taşeron"
        };

        public static string DosyaAdi(HakedisRaporVerisiDto veri, string uzanti)
        {
            // "S-2025/014" gibi numaralardaki dosya adında geçersiz karakterleri temizle.
            var sozlesmeNo = GecersizKarakterler().Replace(veri.SozlesmeNo, "-");
            return $"Hakedis_{sozlesmeNo}_No{veri.Hakedis.DonemNo:00}.{uzanti}";
        }

        [GeneratedRegex(@"[^A-Za-z0-9_\-]")]
        private static partial Regex GecersizKarakterler();
    }

    internal enum Hucre { Metin, Miktar, Para, Katsayi }
    internal record EkTabloSutunu(string Baslik, int Genislik, Hucre Tur = Hucre.Metin);

    /// <summary>Raporun ek tablosu. Hücre değeri metin, decimal veya boştur.</summary>
    internal record EkTablo(string Baslik, IReadOnlyList<EkTabloSutunu> Sutunlar, IReadOnlyList<object?[]> Satirlar);

    internal record IcmalSatiri(string Kod, string Aciklama, decimal Tutar, bool Vurgulu = false, bool Bilgi = false);
}
