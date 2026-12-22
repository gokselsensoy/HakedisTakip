using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Domain.Tests
{
    /// <summary>
    /// Altın senaryolar: her beklenen değer elle hesaplandı ve yorumda gösterildi. Bir test kırılırsa
    /// önce yorumdaki hesap kontrol edilir; beklenen değer "testi geçirmek için" değiştirilmez.
    /// Kuralların kaynağı: docs/hesap-kurallari.md. Yuvarlama: ADR-007.
    /// </summary>
    public class HakedisHesaplayiciAltinTestleri
    {
        private static HakedisIcmali Hesapla(HesapProfili p, decimal onceki, decimal kumulatif, decimal ilkBedel,
            decimal? guncelBedel = null, int oncekiGun = 0, int gun = 0, params ElleKesinti[] elle) =>
            HakedisHesaplayici.Hesapla(new(p, onceki, kumulatif, ilkBedel, guncelBedel, oncekiGun, gun, elle));

        private static HesapProfili OzelProfil(AliciTuru alici = AliciTuru.DigerKdvMukellefi, decimal teminat = 0.05m,
            decimal stopaj = 0, decimal damga = 0, decimal avans = 0, decimal gunlukCeza = 0, decimal cezaTavani = 0) =>
            new(HesapModu.Ozel, 0.20m, alici, 0.40m, "601", 5_000_000m, stopaj, damga, teminat, avans, 1.5m, gunlukCeza, cezaTavani);

        private static decimal Kesinti(HakedisIcmali i, string aciklamaBasi) =>
            i.Satirlar.Single(s => s.Tur == IcmalSatirTuru.Kesinti && s.Aciklama.StartsWith(aciklamaBasi)).Tutar;

        [Fact] // G01
        public void G01_OzelTaseron_EsikAltinda_TevkifatUygulanmaz()
        {
            // Bedel 2.000.000, KDV dahil 2.400.000 < 5.000.000 → tevkifat yok.
            // C 500.000; KDV 100.000; teminat %5 25.000; ödenecek 600.000 − 25.000 = 575.000
            var i = Hesapla(OzelProfil(), 0, 500_000, 2_000_000);
            Assert.False(i.TevkifatUygulandi);
            Assert.Equal(100_000m, i.KdvTutari);
            Assert.Equal(0m, i.TevkifEdilenKdv);
            Assert.Equal(25_000m, i.TeminatKesintisi);
            Assert.Equal(575_000m, i.NetOdenecekTutar);
            Assert.Contains(i.Uyarilar, u => u.StartsWith("KDV tevkifatı uygulanmadı"));
        }

        [Fact] // G02
        public void G02_OzelTaseron_EsikUstunde_Tevkifat4_10()
        {
            // Bedel 5.000.000, KDV dahil 6.000.000 ≥ eşik. C 1.000.000; KDV 200.000; tevkifat 80.000;
            // teminat 50.000; ödenecek 1.200.000 − 130.000 = 1.070.000; yükleniciye ödenen KDV 120.000
            var i = Hesapla(OzelProfil(), 0, 1_000_000, 5_000_000);
            Assert.True(i.TevkifatUygulandi);
            Assert.Equal(80_000m, i.TevkifEdilenKdv);
            Assert.Equal(120_000m, i.YukleniciyeOdenenKdv);
            Assert.Equal(1_070_000m, i.NetOdenecekTutar);
            Assert.Equal(80_000m, Kesinti(i, "KDV tevkifatı"));
            Assert.Contains("kod 601", i.Satirlar.Single(s => s.Aciklama.StartsWith("KDV tevkifatı")).Aciklama);
        }

        [Fact] // G03
        public void G03_EsikSiniri_KdvDahilBedelKurusaYuvarlanipKarsilastirilir()
        {
            // 4.166.666,66 × 1,20 = 4.999.999,992 → 4.999.999,99 < 5.000.000 → uygulanmaz
            var alti = Hesapla(OzelProfil(), 0, 100_000, 4_166_666.66m);
            // 4.166.666,67 × 1,20 = 5.000.000,004 → 5.000.000,00 = eşik → uygulanır (eşik dahil)
            var esit = Hesapla(OzelProfil(), 0, 100_000, 4_166_666.67m);

            Assert.False(alti.TevkifatUygulandi);
            Assert.Equal(115_000m, alti.NetOdenecekTutar);   // 120.000 − 5.000 teminat
            Assert.True(esit.TevkifatUygulandi);
            Assert.Equal(107_000m, esit.NetOdenecekTutar);   // 120.000 − 8.000 tevkifat − 5.000 teminat
        }

        [Fact] // G04
        public void G04_BelirlenmisAlici_TutardanBagimsizTevkifat()
        {
            // Bedel 300.000 (eşiğin çok altı) ama alıcı belirlenmiş alıcı → tevkifat var.
            // C 100.000; KDV 20.000; tevkifat 8.000; teminat 5.000; ödenecek 107.000
            var i = Hesapla(OzelProfil(AliciTuru.BelirlenmisAlici), 0, 100_000, 300_000);
            Assert.True(i.TevkifatUygulandi);
            Assert.Equal(8_000m, i.TevkifEdilenKdv);
            Assert.Equal(107_000m, i.NetOdenecekTutar);
        }

        [Fact] // G05
        public void G05_IsArtisiylaEsikDonemOrtasindaAsilir_TevkifatAsildigiHakedistenBaslar()
        {
            // H1: güncel bedel 4.000.000 (KDV dahil 4.800.000) → yok. C 1.000.000; KDV 200.000; teminat 50.000 → 1.150.000
            var h1 = Hesapla(OzelProfil(), 0, 1_000_000, 4_000_000, guncelBedel: 4_000_000);
            // H2: iş artışıyla 4.500.000 (KDV dahil 5.400.000) → var. C 800.000; KDV 160.000; tevkifat 64.000;
            //     teminat 40.000 → 960.000 − 104.000 = 856.000
            var h2 = Hesapla(OzelProfil(), 1_000_000, 1_800_000, 4_000_000, guncelBedel: 4_500_000);

            Assert.False(h1.TevkifatUygulandi);
            Assert.Equal(1_150_000m, h1.NetOdenecekTutar);
            Assert.True(h2.TevkifatUygulandi);
            Assert.Equal(64_000m, h2.TevkifEdilenKdv);
            Assert.Equal(856_000m, h2.NetOdenecekTutar);
        }

        [Fact] // G06
        public void G06_YillaraYayginOzelIs_Stopaj5()
        {
            // Bedel 10.000.000. C 2.000.000; KDV 400.000; stopaj 100.000; tevkifat 160.000; teminat 100.000
            // kesinti 360.000; ödenecek 2.400.000 − 360.000 = 2.040.000
            var i = Hesapla(OzelProfil(stopaj: 0.05m), 0, 2_000_000, 10_000_000);
            Assert.Equal(100_000m, i.StopajTutari);
            Assert.Equal(360_000m, i.ToplamKesinti);
            Assert.Equal(2_040_000m, i.NetOdenecekTutar);
        }

        [Fact] // G07
        public void G07_KamuRayliSistem_Stopaj1()
        {
            // Bedel 50.000.000. C 10.000.000; KDV 2.000.000; stopaj %1 100.000; damga binde 9,48 94.800;
            // tevkifat 800.000; teminat %3 300.000 → kesinti 1.294.800; ödenecek 12.000.000 − 1.294.800 = 10.705.200
            var i = Hesapla(HesapProfili.Kamu(stopajOrani: 0.01m), 0, 10_000_000, 50_000_000);
            Assert.Equal(100_000m, i.StopajTutari);
            Assert.Equal(94_800m, i.DamgaVergisi);
            Assert.Equal(800_000m, i.TevkifEdilenKdv);
            Assert.Equal(300_000m, i.TeminatKesintisi);
            Assert.Equal(10_705_200m, i.NetOdenecekTutar);
        }

        [Fact] // G08
        public void G08_KamuStandart_KurusluTutar_HerKesintiAyriYuvarlanir()
        {
            // C 3.456.789,12
            // KDV       = 691.357,824     → 691.357,82      tahakkuk 4.148.146,94
            // stopaj %5 = 172.839,456     → 172.839,46
            // damga     = 32.770,3608576  → 32.770,36
            // tevkifat  = 691.357,82×0,4 = 276.543,128 → 276.543,13
            // teminat   = 103.703,6736    → 103.703,67
            // kesinti 585.856,62; ödenecek 3.562.290,32
            var i = Hesapla(HesapProfili.Kamu(), 0, 3_456_789.12m, 20_000_000);
            Assert.Equal(691_357.82m, i.KdvTutari);
            Assert.Equal(4_148_146.94m, i.TahakkukTutari);
            Assert.Equal(172_839.46m, i.StopajTutari);
            Assert.Equal(32_770.36m, i.DamgaVergisi);
            Assert.Equal(276_543.13m, i.TevkifEdilenKdv);
            Assert.Equal(103_703.67m, i.TeminatKesintisi);
            Assert.Equal(585_856.62m, i.ToplamKesinti);
            Assert.Equal(3_562_290.32m, i.NetOdenecekTutar);
        }

        [Fact] // G09
        public void G09_Avans20_Mahsup30_BakiyeSifirlaninca_MahsupDurur()
        {
            // Bedel 10.000.000, avans 2.000.000 (%20) → mahsup oranı %30.
            var p = HesapProfili.Kamu(avansTutari: 2_000_000);
            // H1: C 4.000.000 → mahsup 1.200.000, kalan 800.000.
            //     KDV 800.000; stopaj 200.000; damga 37.920; tevkifat 320.000; avans 1.200.000; teminat 120.000
            //     kesinti 1.877.920 → ödenecek 4.800.000 − 1.877.920 = 2.922.080
            var h1 = Hesapla(p, 0, 4_000_000, 10_000_000);
            // H2: kümülatif 7.000.000 × %30 = 2.100.000 > avans → kümülatif mahsup 2.000.000; bu dönem 800.000
            var h2 = Hesapla(p, 4_000_000, 7_000_000, 10_000_000);
            // H3: avans bitti → 0
            var h3 = Hesapla(p, 7_000_000, 9_000_000, 10_000_000);

            Assert.Equal(1_200_000m, h1.AvansMahsubu);
            Assert.Equal(800_000m, h1.AvansKalanBakiye);
            Assert.Equal(2_922_080m, h1.NetOdenecekTutar);
            Assert.Equal(800_000m, h2.AvansMahsubu);
            Assert.Equal(0m, h2.AvansKalanBakiye);
            Assert.Contains(h2.Uyarilar, u => u.Contains("tamamı"));
            Assert.Equal(0m, h3.AvansMahsubu);
        }

        [Fact] // G10
        public void G10_KusuratliAvansOrani_KumulatifFarkYontemi()
        {
            // Bedel 3.000.000, avans 450.000 (%15) → mahsup oranı 0,225. Eşik altı, teminatsız.
            var p = OzelProfil(teminat: 0, avans: 450_000);
            // H1: 333.333,33 × 0,225 = 74.999,99925 → 75.000,00. KDV 66.666,666 → 66.666,67; tahakkuk 400.000,00
            //     ödenecek 400.000,00 − 75.000,00 = 325.000,00
            var h1 = Hesapla(p, 0, 333_333.33m, 3_000_000);
            // H2: kümülatif 666.666,67 × 0,225 = 150.000,00075 → 150.000,00; bu dönem 75.000,00
            var h2 = Hesapla(p, 333_333.33m, 666_666.67m, 3_000_000);

            Assert.Equal(75_000m, h1.AvansMahsubu);
            Assert.Equal(325_000m, h1.NetOdenecekTutar);
            Assert.Equal(75_000m, h2.AvansMahsubu);
            Assert.Equal(300_000m, h2.AvansKalanBakiye);
        }

        [Fact] // G11
        public void G11_GecikmeCezasi_IlkSozlesmeBedelineGore()
        {
            // Bedel 10.000.000, günlük binde 0,6, 10 gün → 0,0006 × 10 × 10.000.000 = 60.000
            // C 1.000.000; KDV 200.000; stopaj 50.000; damga 9.480; tevkifat 80.000; ceza 60.000; teminat 30.000
            // kesinti 229.480 → ödenecek 1.200.000 − 229.480 = 970.520
            var i = Hesapla(HesapProfili.Kamu(gunlukGecikmeCezasiOrani: 0.0006m), 0, 1_000_000, 10_000_000, gun: 10);
            Assert.Equal(60_000m, i.GecikmeCezasi);
            Assert.Equal(970_520m, i.NetOdenecekTutar);
        }

        [Fact] // G12
        public void G12_GecikmeCezasiTavani_AsilmazVeUyarir()
        {
            // Bedel 1.000.000, günlük %1, tavan %15 = 150.000. Önceki 10 gün (100.000 kesilmiş), bu dönem 10 gün:
            // kümülatif min(200.000, 150.000) = 150.000 → bu dönem 50.000.
            // C 500.000; KDV 100.000; eşik altı → tevkifat 0; teminatsız → ödenecek 600.000 − 50.000 = 550.000
            var i = Hesapla(OzelProfil(teminat: 0, gunlukCeza: 0.01m, cezaTavani: 0.15m), 0, 500_000, 1_000_000, oncekiGun: 10, gun: 10);
            Assert.Equal(50_000m, i.GecikmeCezasi);
            Assert.Equal(550_000m, i.NetOdenecekTutar);
            Assert.Contains(i.Uyarilar, u => u.Contains("tavana"));
        }

        [Fact] // G13
        public void G13_OzelSozlesmedeDamgaVergisiOpsiyonel()
        {
            // Damga binde 9,48 açık: C 100.000 → 948. Teminat 5.000. Eşik altı.
            // ödenecek 120.000 − 948 − 5.000 = 114.052
            var acik = Hesapla(OzelProfil(damga: 0.00948m), 0, 100_000, 1_000_000);
            var kapali = Hesapla(OzelProfil(), 0, 100_000, 1_000_000);
            Assert.Equal(948m, acik.DamgaVergisi);
            Assert.Equal(114_052m, acik.NetOdenecekTutar);
            Assert.Equal(0m, kapali.DamgaVergisi);
            Assert.DoesNotContain(kapali.Satirlar, s => s.Aciklama.StartsWith("Damga"));
        }

        [Fact] // G14
        public void G14_Kamu_SgkVeVergiBorcuAyriSatirlarda_KamuSirasiyla()
        {
            // C 1.000.000; KDV 200.000; stopaj 50.000; damga 9.480; tevkifat 80.000; SGK 45.000,50; vergi 3.250,25;
            // teminat 30.000 → kesinti 217.730,75; ödenecek 1.200.000 − 217.730,75 = 982.269,25
            var i = Hesapla(HesapProfili.Kamu(), 0, 1_000_000, 10_000_000, elle: new[]
            {
                new ElleKesinti(HakedisKesintiTuru.SgkBorcuMahsubu, "SGK borç yazısı", 45_000.50m),
                new ElleKesinti(HakedisKesintiTuru.VergiBorcuMahsubu, "Vergi dairesi yazısı", 3_250.25m)
            });

            Assert.Equal(217_730.75m, i.ToplamKesinti);
            Assert.Equal(982_269.25m, i.NetOdenecekTutar);
            var kesintiler = i.Satirlar.Where(s => s.Tur == IcmalSatirTuru.Kesinti).Select(s => s.Aciklama.Split(' ')[0]).ToArray();
            Assert.Equal(new[] { "Gelir/kurumlar", "Damga", "KDV", "SGK", "Vergi", "Teminat" }, kesintiler);
            Assert.Contains(i.Uyarilar, u => u.Contains("SGK ve vergi borcu"));
        }

        [Fact] // G15
        public void G15_TaseronZinciri_HerHalkaKendiSozlesmesineGoreTevkifatYapar()
        {
            // Ana yüklenici → taşeron: sözleşme 6.000.000 (KDV dahil 7.200.000) → tevkifat var; stopaj %5 alt yükleniciye de.
            // C 1.500.000; KDV 300.000; stopaj 75.000; tevkifat 120.000; teminat 75.000 → ödenecek 1.800.000 − 270.000 = 1.530.000
            var taseron = Hesapla(OzelProfil(stopaj: 0.05m), 0, 1_500_000, 6_000_000);
            // Taşeron → alt taşeron: sözleşme 1.000.000 → eşik altı, tevkifat yok.
            // C 200.000; KDV 40.000; stopaj 10.000; teminat 10.000 → 240.000 − 20.000 = 220.000
            var altTaseron = Hesapla(OzelProfil(stopaj: 0.05m), 0, 200_000, 1_000_000);

            Assert.Equal(1_530_000m, taseron.NetOdenecekTutar);
            Assert.True(taseron.TevkifatUygulandi);
            Assert.Equal(220_000m, altTaseron.NetOdenecekTutar);
            Assert.False(altTaseron.TevkifatUygulandi);
        }

        [Fact] // G16
        public void G16_DuzeltmeHakedisi_EksiTutar_TeminatIadeEdilir_StopajKesilmez()
        {
            // Önceki 1.000.000, kümülatif 900.000 → C −100.000. KDV −20.000; tevkifat −8.000; stopaj 0 (matrah eksi);
            // teminat −5.000 (iade). Tahakkuk −120.000; kesinti −13.000; ödenecek −107.000
            var i = Hesapla(OzelProfil(stopaj: 0.05m), 1_000_000, 900_000, 10_000_000);
            Assert.Equal(-100_000m, i.BuDonemIsTutari);
            Assert.Equal(0m, i.StopajTutari);
            Assert.Equal(-5_000m, i.TeminatKesintisi);
            Assert.Equal(-107_000m, i.NetOdenecekTutar);
            Assert.Contains(i.Uyarilar, u => u.Contains("eksi"));
        }

        [Fact] // G17
        public void G17_EskiModeldenDonusum_EskiDavranisiKorur()
        {
            // Faz 1 öncesi sözleşme: teminat %5, KDV %20, tevkifat 4/10 "her zaman". C 2.008.000 →
            // KDV 401.600; tevkifat 160.640; teminat 100.400; ödenecek 2.148.560 (eski HakedisTests ile aynı)
            var i = Hesapla(HesapProfili.EskiOranlardan(new KesintiOranlari(0.05m, 0.20m, 0.40m)), 0, 2_008_000, 3_780_000);
            Assert.Equal(2_148_560m, i.NetOdenecekTutar);
        }

        // ---- Değişmezler (rastgele girdilerle, sabit tohum) ----

        [Fact]
        public void Degismez_Odenecek_TahakkuktanKesintilerinFarki_VeSatirlarTutarli()
        {
            var rnd = new Random(20261220);
            for (var n = 0; n < 500; n++)
            {
                var bedel = rnd.Next(100_000, 100_000_000);
                var p = rnd.Next(2) == 0
                    ? HesapProfili.Kamu(avansTutari: bedel * 0.2m, gunlukGecikmeCezasiOrani: 0.0006m, gecikmeCezasiTavanOrani: 0.15m)
                    : OzelProfil(stopaj: 0.05m, avans: bedel * 0.1m);
                var onceki = Math.Round((decimal)rnd.NextDouble() * bedel, 2);
                var kumulatif = Math.Round(onceki + (decimal)rnd.NextDouble() * (bedel - onceki), 2);
                var i = Hesapla(p, onceki, kumulatif, bedel, oncekiGun: rnd.Next(0, 50), gun: p.GunlukGecikmeCezasiOrani > 0 ? rnd.Next(0, 30) : 0);

                Assert.Equal(i.TahakkukTutari - i.ToplamKesinti, i.NetOdenecekTutar);
                Assert.Equal(i.ToplamKesinti, i.Satirlar.Where(s => s.Tur == IcmalSatirTuru.Kesinti).Sum(s => s.Tutar));
                Assert.Equal(i.NetOdenecekTutar, i.Satirlar.Single(s => s.Kod == "N").Tutar);
                Assert.Equal(i.BuDonemIsTutari + i.KdvTutari, i.TahakkukTutari);
                Assert.All(i.Satirlar, s => Assert.Equal(Math.Round(s.Tutar, 2), s.Tutar));
            }
        }

        [Fact]
        public void Degismez_DonemMahsuplarininToplami_AvansiAsmaz_IsBitinceAvansaEsitOlur()
        {
            var rnd = new Random(7);
            for (var n = 0; n < 200; n++)
            {
                var bedel = rnd.Next(1_000_000, 50_000_000);
                var avans = Math.Round(bedel * (decimal)(0.05 + rnd.NextDouble() * 0.15), 2);
                var p = OzelProfil(avans: avans);
                decimal onceki = 0, toplamMahsup = 0;
                while (onceki < bedel)
                {
                    var kumulatif = Math.Min(bedel, Math.Round(onceki + (decimal)rnd.NextDouble() * bedel / 3 + 1, 2));
                    var i = Hesapla(p, onceki, kumulatif, bedel);
                    toplamMahsup += i.AvansMahsubu;
                    Assert.True(i.AvansMahsubu >= 0);
                    Assert.True(toplamMahsup <= avans);
                    Assert.Equal(avans - toplamMahsup, i.AvansKalanBakiye);
                    onceki = kumulatif;
                }
                Assert.Equal(avans, toplamMahsup);
            }
        }

        // ---- Aggregate davranışı ----

        private static Sozlesme KamuSozlesmesi(decimal avans = 0, decimal gunlukCeza = 0)
        {
            var s = Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "K-001", "Okul inşaatı", new DateOnly(2026, 1, 5),
                HesapProfili.Kamu(avansTutari: avans, gunlukGecikmeCezasiOrani: gunlukCeza));
            s.KalemEkle("15.150.1005", "C30 hazır beton", "m³", 1_000, 10_000); // 10.000.000
            s.Aktiflestir();
            return s;
        }

        [Fact]
        public void Hakedis_ProfiliVeIlkBedeli_KopyalarVeGecikmeGunuSonrakiHakediseTasinir()
        {
            var s = KamuSozlesmesi(gunlukCeza: 0.0006m);
            var h1 = Hakedis.Olustur(s, null, new(2026, 1, 1), new(2026, 1, 31));
            h1.KumulatifMiktarGir(h1.Kalemler.Single().Id, 100);   // 1.000.000
            h1.GecikmeGunuGir(10);                                   // 60.000
            Assert.Equal(970_520m, h1.NetOdenecekTutar);             // G11 ile aynı
            h1.OnayaGonder(); h1.Onayla();

            var h2 = Hakedis.Olustur(s, h1, new(2026, 2, 1), new(2026, 2, 28));
            Assert.Equal(HesapModu.Kamu, h2.HesapProfili.Mod);
            Assert.Equal(10_000_000m, h2.IlkSozlesmeBedeli);
            Assert.Equal(10, h2.OncekiGecikmeGunu);
        }

        [Fact]
        public void AvansTanimliSozlesmede_ElleAvansMahsubuEklenemez()
        {
            var s = KamuSozlesmesi(avans: 2_000_000);
            var h = Hakedis.Olustur(s, null, new(2026, 1, 1), new(2026, 1, 31));
            var ex = Assert.Throws<DomainException>(() => h.KesintiEkle(HakedisKesintiTuru.AvansMahsubu, "elle", 1_000));
            Assert.Equal(DomainErrorCodes.AvansMahsubuOtomatik, ex.ErrorCode);
        }

        [Fact]
        public void CezaOraniYoksa_GecikmeGunuGirilemez()
        {
            var h = Hakedis.Olustur(KamuSozlesmesi(), null, new(2026, 1, 1), new(2026, 1, 31));
            var ex = Assert.Throws<DomainException>(() => h.GecikmeGunuGir(5));
            Assert.Equal(DomainErrorCodes.GecikmeCezasiTanimsiz, ex.ErrorCode);
        }
    }
}
