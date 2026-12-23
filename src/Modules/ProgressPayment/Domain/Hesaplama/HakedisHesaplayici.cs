using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Domain.Hesaplama
{
    /// <summary>Hesaba giren elle eklenmiş kesinti.</summary>
    public record ElleKesinti(HakedisKesintiTuru Tur, string Aciklama, decimal Tutar);

    /// <summary>
    /// Hakediş hesabının tüm girdisi. Hesap yalnız buna bağlıdır (veritabanı, saat, kullanıcı yok);
    /// bu yüzden aynı girdi her zaman aynı icmali verir ve altın senaryo testleriyle sabitlenebilir.
    /// </summary>
    /// <param name="Profil">Sözleşmeden kopyalanan hesap kuralları.</param>
    /// <param name="OncekiKumulatifIsTutari">Önceki hakedişlerin toplam iş tutarı (KDV hariç).</param>
    /// <param name="KumulatifIsTutari">Bu hakediş dahil toplam iş tutarı (KDV hariç).</param>
    /// <param name="IlkSozlesmeBedeli">İlk sözleşme bedeli (KDV hariç). Avans mahsup oranı ve gecikme cezası buna göre.</param>
    /// <param name="GuncelSozlesmeBedeli">İş artışı/fiyat farkı dahil güncel bedel (KDV hariç). Tevkifat eşiği buna göre. Boşsa ilk bedel.</param>
    /// <param name="FiyatFarkiTutari">Bu hakedişte ödenecek (eksi ise kesilecek) fiyat farkı. Sözleşmede fiyat farkı yoksa null.</param>
    /// <param name="OncekiFiyatFarki">Önceki hakedişlerde ödenen fiyat farkı; yalnız tevkifat eşiği izlemesinde kullanılır.</param>
    /// <param name="OncekiGecikmeGunu">Önceki hakedişlerde cezalandırılmış toplam gecikme günü.</param>
    /// <param name="BuDonemGecikmeGunu">Bu dönemde cezalandırılacak gecikme günü.</param>
    /// <param name="Kesin">Kesin (son) hakediş: avansın kalanı tamamen mahsup edilir.</param>
    /// <param name="TeminatKesilmez">Kesin kabulü yapılmış işin kesin hakedişi: iade zamanı gelen teminat yeniden kesilmez.</param>
    public record HakedisHesapGirdisi(
        HesapProfili Profil,
        decimal OncekiKumulatifIsTutari,
        decimal KumulatifIsTutari,
        decimal IlkSozlesmeBedeli,
        decimal? GuncelSozlesmeBedeli = null,
        int OncekiGecikmeGunu = 0,
        int BuDonemGecikmeGunu = 0,
        IReadOnlyList<ElleKesinti>? ElleKesintiler = null,
        decimal? FiyatFarkiTutari = null,
        decimal OncekiFiyatFarki = 0,
        bool Kesin = false,
        bool TeminatKesilmez = false);

    public enum IcmalSatirTuru
    {
        Tutar = 1,
        AraToplam = 2,
        Kesinti = 3,
        Bilgi = 4,
        Sonuc = 5
    }

    /// <summary>Raporda ve ekranda aynen gösterilen icmal satırı. Kesintiler pozitif yazılır.</summary>
    public record IcmalSatiri(string Kod, string Aciklama, decimal Tutar, IcmalSatirTuru Tur);

    /// <summary>Hakediş icmali: tüm tutarlar kuruşa yuvarlanmış, satırlar raporlama sırasında.</summary>
    public record HakedisIcmali(
        decimal KumulatifIsTutari,
        decimal OncekiIsTutari,
        decimal BuDonemIsTutari,
        decimal KdvTutari,
        decimal TahakkukTutari,
        bool TevkifatUygulandi,
        decimal TevkifEdilenKdv,
        decimal YukleniciyeOdenenKdv,
        decimal StopajTutari,
        decimal DamgaVergisi,
        decimal TeminatKesintisi,
        decimal AvansMahsubu,
        decimal AvansKalanBakiye,
        decimal GecikmeCezasi,
        decimal ElleKesintilerToplami,
        decimal ToplamKesinti,
        decimal NetOdenecekTutar,
        decimal FiyatFarkiTutari,
        decimal FiyatFarkiTeminati,
        IReadOnlyList<IcmalSatiri> Satirlar,
        IReadOnlyList<string> Uyarilar);

    /// <summary>
    /// Hakediş hesap motoru. Saf fonksiyon: <see cref="Hesapla"/> girdiden icmal üretir, hiçbir durumu değiştirmez.
    ///
    /// Sıra (kamu hakediş raporu düzeni):
    ///   C = kümülatif iş − önceki iş        (bu hakediş iş tutarı, KDV hariç)
    ///   F = fiyat farkı (sözleşmede varsa)   G = C + F (yoksa G = C)
    ///   D = G × KDV                          E = G + D (tahakkuk)
    ///   Kesintiler: stopaj, damga vergisi, tevkif edilen KDV, SGK ve vergi borcu, avans mahsubu,
    ///               gecikme cezası, teminat, diğer elle kesintiler
    ///   Ödenecek = E − Σ kesinti
    ///
    /// Yuvarlama (ADR-007): her tutar ayrı ayrı kuruşa, sıfırdan uzağa yuvarlanır; toplamlar yuvarlanmış
    /// tutarların toplamıdır. Avans mahsubu ve gecikme cezası kümülatif hesaplanıp farkı alınır, böylece
    /// dönemlerin toplamı kuruşu kuruşuna kümülatif tutara (ve tavana) eşit olur.
    /// Kuralların kaynağı: docs/hesap-kurallari.md.
    /// </summary>
    public static class HakedisHesaplayici
    {
        public static HakedisIcmali Hesapla(HakedisHesapGirdisi g)
        {
            ArgumentNullException.ThrowIfNull(g);
            ArgumentNullException.ThrowIfNull(g.Profil);
            if (g.OncekiGecikmeGunu < 0 || g.BuDonemGecikmeGunu < 0)
                throw new ArgumentOutOfRangeException(nameof(g), "Gecikme günü negatif olamaz.");

            var p = g.Profil;
            var R = (Func<decimal, decimal>)ParaHesabi.Yuvarla;
            var uyarilar = new List<string>();

            var kumulatif = R(g.KumulatifIsTutari);
            var onceki = R(g.OncekiKumulatifIsTutari);
            var c = kumulatif - onceki;
            var f = R(g.FiyatFarkiTutari ?? 0);
            var matrah = c + f;
            var pozitifMatrah = Math.Max(matrah, 0);

            // 1) KDV ve tevkifat
            var kdv = R(matrah * p.KdvOrani);
            var guncelBedel = (g.GuncelSozlesmeBedeli ?? g.IlkSozlesmeBedeli) + R(g.OncekiFiyatFarki) + f;
            var guncelBedelKdvDahil = R(guncelBedel * (1 + p.KdvOrani));
            var tevkifatUygulanir = p.KdvTevkifatOrani > 0 &&
                (p.AliciTuru == AliciTuru.BelirlenmisAlici || guncelBedelKdvDahil >= p.TevkifatEsigiKdvDahil);
            var tevkifat = tevkifatUygulanir ? R(kdv * p.KdvTevkifatOrani) : 0m;
            if (p.KdvTevkifatOrani > 0 && !tevkifatUygulanir)
                uyarilar.Add($"KDV tevkifatı uygulanmadı: KDV dahil sözleşme bedeli ({guncelBedelKdvDahil:N2}) " +
                             $"eşiğin ({p.TevkifatEsigiKdvDahil:N2}) altında. Bedel iş artışıyla eşiği geçerse geçtiği hakedişten itibaren uygulanır.");

            // 2) Stopaj ve damga vergisi: matrah bu hakedişin KDV hariç tutarı, fiyat farkı dahil (eksi hakedişte kesinti yok)
            var stopaj = R(pozitifMatrah * p.StopajOrani);
            var damga = R(pozitifMatrah * p.DamgaVergisiOrani);

            // 3) Teminat: düzeltme hakedişinde (C < 0) eksi çıkar, yani kesilmiş teminat iade edilir
            //    Kesin kabulden sonra yeni teminat kesilmez, kesilmişin iadesi teminat defterinden yapılır (kural 11).
            var teminat = g.TeminatKesilmez ? 0 : R(c * p.TeminatOrani);
            var fiyatFarkiTeminati = g.TeminatKesilmez ? 0 : R(f * p.FiyatFarkiTeminatOrani);

            // 4) Avans mahsubu: kümülatif mahsup = min(kümülatif iş × mahsup oranı, avans)
            decimal avansMahsubu = 0, avansKalan = 0;
            if (p.AvansTutari > 0)
            {
                if (g.IlkSozlesmeBedeli <= 0)
                    throw new ArgumentException("Avans mahsubu için ilk sözleşme bedeli sıfırdan büyük olmalıdır.", nameof(g));
                var mahsupOrani = p.AvansTutari / g.IlkSozlesmeBedeli * p.AvansMahsupKatsayisi;
                decimal KumulatifMahsup(decimal isTutari) => Math.Min(R(Math.Max(isTutari, 0) * mahsupOrani), p.AvansTutari);
                var kumulatifMahsup = g.Kesin ? p.AvansTutari : KumulatifMahsup(kumulatif);
                avansMahsubu = kumulatifMahsup - KumulatifMahsup(onceki);
                avansKalan = p.AvansTutari - kumulatifMahsup;
                if (avansKalan == 0 && avansMahsubu > 0)
                    uyarilar.Add("Avansın tamamı bu hakedişle mahsup edildi.");
            }

            // 5) Gecikme cezası: kümülatif ceza = min(oran × gün × ilk bedel, tavan)
            decimal gecikmeCezasi = 0;
            if (p.GunlukGecikmeCezasiOrani > 0 && g.BuDonemGecikmeGunu > 0)
            {
                var tavan = p.GecikmeCezasiTavanOrani > 0 ? R(g.IlkSozlesmeBedeli * p.GecikmeCezasiTavanOrani) : decimal.MaxValue;
                decimal KumulatifCeza(int gun) => Math.Min(R(p.GunlukGecikmeCezasiOrani * gun * g.IlkSozlesmeBedeli), tavan);
                var oncekiCeza = KumulatifCeza(g.OncekiGecikmeGunu);
                var kumulatifCeza = KumulatifCeza(g.OncekiGecikmeGunu + g.BuDonemGecikmeGunu);
                gecikmeCezasi = kumulatifCeza - oncekiCeza;
                if (kumulatifCeza == tavan)
                    uyarilar.Add($"Gecikme cezası tavana ulaştı ({tavan:N2}). Kamu sözleşmelerinde bu durum fesih sebebi olabilir.");
            }

            // 6) Elle kesintiler
            var elle = g.ElleKesintiler ?? Array.Empty<ElleKesinti>();
            decimal Topla(params HakedisKesintiTuru[] turler) => elle.Where(k => turler.Contains(k.Tur)).Sum(k => R(k.Tutar));
            var sgk = Topla(HakedisKesintiTuru.SgkBorcuMahsubu);
            var vergiBorcu = Topla(HakedisKesintiTuru.VergiBorcuMahsubu);
            var elleToplam = elle.Sum(k => R(k.Tutar));

            var tahakkuk = matrah + kdv;
            var toplamKesinti = stopaj + damga + tevkifat + avansMahsubu + gecikmeCezasi + teminat + fiyatFarkiTeminati + elleToplam;
            var net = tahakkuk - toplamKesinti;

            if (p.Mod == HesapModu.Kamu)
                uyarilar.Add($"Ödeme öncesi SGK ve vergi borcu sorgulanmalı (sınırlar: SGK {MevzuatVarsayilanlari.KamuSgkBorcSiniri:N0} TL, " +
                             $"vergi {MevzuatVarsayilanlari.KamuVergiBorcEsigi:N0} TL); borç varsa ilgili kesinti türüyle eklenmeli.");
            if (g.TeminatKesilmez && (p.TeminatOrani > 0 || p.FiyatFarkiTeminatOrani > 0))
                uyarilar.Add("Kesin kabul yapıldığı için bu hakedişten teminat kesilmedi.");
            if (net < 0)
                uyarilar.Add("Kesintiler tahakkuku aşıyor; ödenecek tutar eksi.");

            // Satırlar
            var fiyatFarkiVar = g.FiyatFarkiTutari is not null;
            var m = fiyatFarkiVar ? "G" : "C"; // vergi matrahının satır kodu
            var s = new List<IcmalSatiri>
            {
                new("A", "Kümülatif iş tutarı (bu hakediş dahil)", kumulatif, IcmalSatirTuru.Tutar),
                new("B", "Önceki hakedişlerin iş tutarı", onceki, IcmalSatirTuru.Tutar),
                new("C", "Bu hakediş iş tutarı (A − B)", c, IcmalSatirTuru.AraToplam)
            };
            if (fiyatFarkiVar)
            {
                s.Add(new("F", "Fiyat farkı", f, IcmalSatirTuru.Tutar));
                s.Add(new("G", "Fiyat farkı dahil tutar (C + F)", matrah, IcmalSatirTuru.AraToplam));
            }
            s.Add(new("D", $"KDV ({Yuzde(p.KdvOrani)})", kdv, IcmalSatirTuru.Tutar));
            s.Add(new("E", $"Tahakkuk tutarı ({m} + D)", tahakkuk, IcmalSatirTuru.AraToplam));
            var no = 0;
            void Kesinti(string aciklama, decimal tutar) => s.Add(new($"K{++no}", aciklama, tutar, IcmalSatirTuru.Kesinti));

            if (p.StopajOrani > 0) Kesinti($"Gelir/kurumlar vergisi stopajı ({m} × {Yuzde(p.StopajOrani)})", stopaj);
            if (p.DamgaVergisiOrani > 0) Kesinti($"Damga vergisi ({m} × binde {(p.DamgaVergisiOrani * 1000).ToString("0.##", Tr)})", damga);
            if (p.KdvTevkifatOrani > 0)
                Kesinti(tevkifatUygulanir
                    ? $"KDV tevkifatı (D × {Kesir(p.KdvTevkifatOrani)}, kod {p.TevkifatKodu})"
                    : "KDV tevkifatı (eşik altı, uygulanmadı)", tevkifat);
            if (sgk != 0) Kesinti("SGK borcu mahsubu", sgk);
            if (vergiBorcu != 0) Kesinti("Vergi borcu mahsubu", vergiBorcu);
            if (p.AvansTutari > 0) Kesinti($"Avans mahsubu (kalan bakiye {avansKalan.ToString("N2", Tr)})", avansMahsubu);
            if (gecikmeCezasi != 0) Kesinti($"Gecikme cezası ({g.BuDonemGecikmeGunu} gün)", gecikmeCezasi);
            if (p.TeminatOrani > 0) Kesinti($"Teminat kesintisi (C × {Yuzde(p.TeminatOrani)})", teminat);
            if (fiyatFarkiVar && p.FiyatFarkiTeminatOrani > 0) Kesinti($"Fiyat farkı teminatı (F × {Yuzde(p.FiyatFarkiTeminatOrani)})", fiyatFarkiTeminati);
            foreach (var k in elle.Where(k => k.Tur is not (HakedisKesintiTuru.SgkBorcuMahsubu or HakedisKesintiTuru.VergiBorcuMahsubu)))
                Kesinti($"{KesintiAdi(k.Tur)}: {k.Aciklama}", R(k.Tutar));

            s.Add(new("T", "Kesintiler toplamı", toplamKesinti, IcmalSatirTuru.AraToplam));
            s.Add(new("N", "ÖDENECEK TUTAR (E − T)", net, IcmalSatirTuru.Sonuc));
            if (tevkifatUygulanir)
                s.Add(new("i", "Bilgi: yükleniciye ödenen KDV (D − tevkifat); tevkif edilen KDV'yi alıcı beyan eder", kdv - tevkifat, IcmalSatirTuru.Bilgi));

            return new HakedisIcmali(kumulatif, onceki, c, kdv, tahakkuk, tevkifatUygulanir, tevkifat, kdv - tevkifat,
                stopaj, damga, teminat, avansMahsubu, avansKalan, gecikmeCezasi, elleToplam, toplamKesinti, net, f, fiyatFarkiTeminati, s, uyarilar);
        }

        private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        private static string Yuzde(decimal oran) => "%" + (oran * 100).ToString("0.##", Tr);
        private static string Kesir(decimal oran) => oran * 10 == Math.Round(oran * 10) ? $"{oran * 10:0}/10" : Yuzde(oran);

        public static string KesintiAdi(HakedisKesintiTuru tur) => tur switch
        {
            HakedisKesintiTuru.Ceza => "Ceza",
            HakedisKesintiTuru.MalzemeMahsubu => "Malzeme mahsubu",
            HakedisKesintiTuru.AvansMahsubu => "Avans mahsubu",
            HakedisKesintiTuru.GiderMahsubu => "Gider mahsubu",
            HakedisKesintiTuru.SgkBorcuMahsubu => "SGK borcu mahsubu",
            HakedisKesintiTuru.VergiBorcuMahsubu => "Vergi borcu mahsubu",
            _ => "Diğer"
        };
    }
}
