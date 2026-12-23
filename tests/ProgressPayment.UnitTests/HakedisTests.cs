using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Events;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Domain.Tests
{
    /// <summary>
    /// Örnek senaryo: Kaba inşaat taşeron sözleşmesi
    ///   Teminat %5, KDV %20, KDV tevkifatı 4/10
    ///   15.150.1005  C30 hazır beton        400 m³  × 3.200 ₺
    ///   15.160.1003  Nervürlü inşaat demiri  50 ton × 32.000 ₺
    ///   15.180.1003  Plywood kalıp         2000 m²  × 450 ₺
    /// </summary>
    public class HakedisTests
    {
        private static readonly DateOnly Ocak1 = new(2026, 1, 1);
        private static readonly DateOnly Ocak31 = new(2026, 1, 31);
        private static readonly DateOnly Subat1 = new(2026, 2, 1);
        private static readonly DateOnly Subat28 = new(2026, 2, 28);

        private static Sozlesme AktifSozlesme()
        {
            var s = Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "TS-001", "Kaba inşaat işleri",
                new DateOnly(2025, 12, 15), new KesintiOranlari(0.05m, 0.20m, 0.40m));
            s.KalemEkle("15.150.1005", "C30 hazır beton", "m³", 400, 3_200);
            s.KalemEkle("15.160.1003", "Nervürlü inşaat demiri", "ton", 50, 32_000);
            s.KalemEkle("15.180.1003", "Plywood kalıp", "m²", 2_000, 450);
            s.Aktiflestir();
            return s;
        }

        private static HakedisKalemi Kalem(Hakedis h, string pozNo) => h.Kalemler.Single(k => k.PozNo == pozNo);

        private static void MiktarGir(Hakedis h, string pozNo, decimal kumulatif) =>
            h.KumulatifMiktarGir(Kalem(h, pozNo).Id, kumulatif);

        private static Hakedis OnayliIlkHakedis(Sozlesme s)
        {
            var h = Hakedis.Olustur(s, null, Ocak1, Ocak31);
            MiktarGir(h, "15.150.1005", 315);
            MiktarGir(h, "15.160.1003", 20);
            MiktarGir(h, "15.180.1003", 800);
            h.OnayaGonder();
            h.Onayla();
            return h;
        }

        [Fact]
        public void IlkHakedis_IcmalTutarlari_DogruHesaplanir()
        {
            var h = Hakedis.Olustur(AktifSozlesme(), null, Ocak1, Ocak31);
            MiktarGir(h, "15.150.1005", 315);   // 1.008.000
            MiktarGir(h, "15.160.1003", 20);    //   640.000
            MiktarGir(h, "15.180.1003", 800);   //   360.000

            Assert.Equal(1, h.DonemNo);
            Assert.Equal(2_008_000m, h.BuDonemIsTutari);
            Assert.Equal(401_600m, h.KdvTutari);          // %20
            Assert.Equal(160_640m, h.KdvTevkifatTutari);  // KDV'nin 4/10'u
            Assert.Equal(100_400m, h.TeminatKesintisi);   // %5
            Assert.Equal(2_148_560m, h.NetOdenecekTutar); // 2.008.000 + 401.600 - 160.640 - 100.400
        }

        [Fact]
        public void IkinciHakedis_OncekiMiktarlari_OnayliHakedistenAlir_VeSadeceFarkiOder()
        {
            var s = AktifSozlesme();
            var h1 = OnayliIlkHakedis(s);

            var h2 = Hakedis.Olustur(s, h1, Subat1, Subat28);
            MiktarGir(h2, "15.150.1005", 400); // kümülatif 400, önceki 315 => bu dönem 85 m³

            var beton = Kalem(h2, "15.150.1005");
            Assert.Equal(2, h2.DonemNo);
            Assert.Equal(315m, beton.OncekiKumulatifMiktar);
            Assert.Equal(85m, beton.BuDonemMiktari);
            Assert.Equal(272_000m, beton.BuDonemTutari);
            Assert.Equal(272_000m, h2.BuDonemIsTutari); // diğer kalemlerde bu dönem iş yok
            Assert.Equal(1_280_000m + 640_000m + 360_000m, h2.KumulatifIsTutari);
        }

        [Fact]
        public void OncekiHakedisOnaylanmadan_YeniHakedisOlusturulamaz()
        {
            var s = AktifSozlesme();
            var h1 = Hakedis.Olustur(s, null, Ocak1, Ocak31);

            var ex = Assert.Throws<DomainException>(() => Hakedis.Olustur(s, h1, Subat1, Subat28));
            Assert.Equal(DomainErrorCodes.OncekiHakedisOnaylanmamis, ex.ErrorCode);
        }

        [Fact]
        public void YeniDonem_OncekiDonemleCakisamaz()
        {
            var s = AktifSozlesme();
            var h1 = OnayliIlkHakedis(s);

            var ex = Assert.Throws<DomainException>(() => Hakedis.Olustur(s, h1, Ocak31, Subat28));
            Assert.Equal(DomainErrorCodes.HakedisDonemGecersiz, ex.ErrorCode);
        }

        [Fact]
        public void OnaylanmisHakedis_Degistirilemez()
        {
            var h = OnayliIlkHakedis(AktifSozlesme());

            var ex1 = Assert.Throws<DomainException>(() => MiktarGir(h, "15.150.1005", 350));
            var ex2 = Assert.Throws<DomainException>(() => h.KesintiEkle(HakedisKesintiTuru.Ceza, "Gecikme", 1_000));
            Assert.Equal(DomainErrorCodes.HakedisDuzenlenemez, ex1.ErrorCode);
            Assert.Equal(DomainErrorCodes.HakedisDuzenlenemez, ex2.ErrorCode);
        }

        [Fact]
        public void KumulatifMiktar_SozlesmeMiktariniAsamaz()
        {
            var h = Hakedis.Olustur(AktifSozlesme(), null, Ocak1, Ocak31);

            var ex = Assert.Throws<DomainException>(() => MiktarGir(h, "15.150.1005", 400.001m));
            Assert.Equal(DomainErrorCodes.SozlesmeMiktariAsildi, ex.ErrorCode);
        }

        [Fact]
        public void KumulatifMiktar_OncekindenAzGirilirse_BuDonemEksiCikar_Duzeltme()
        {
            var s = AktifSozlesme();
            var h1 = OnayliIlkHakedis(s);

            var h2 = Hakedis.Olustur(s, h1, Subat1, Subat28);
            MiktarGir(h2, "15.180.1003", 780); // önceki dönemde 20 m² fazla ölçülmüş

            Assert.Equal(-20m, Kalem(h2, "15.180.1003").BuDonemMiktari);
            Assert.Equal(-9_000m, h2.BuDonemIsTutari);
        }

        [Fact]
        public void ElleKesintiler_NetTutardanDusulur()
        {
            var h = Hakedis.Olustur(AktifSozlesme(), null, Ocak1, Ocak31);
            MiktarGir(h, "15.150.1005", 100); // 320.000
            h.KesintiEkle(HakedisKesintiTuru.MalzemeMahsubu, "Şantiyeye verilen 2 ton demir", 64_000);
            h.KesintiEkle(HakedisKesintiTuru.Ceza, "İSG ihlali", 5_000);

            // 320.000 + 64.000 (KDV) - 25.600 (tevkifat) - 16.000 (teminat) - 69.000 (diğer)
            Assert.Equal(69_000m, h.DigerKesintilerToplami);
            Assert.Equal(273_400m, h.NetOdenecekTutar);
        }

        [Fact]
        public void Reddedilen_Hakedis_TaslagaDoner_VeDuzenlenebilir()
        {
            var h = Hakedis.Olustur(AktifSozlesme(), null, Ocak1, Ocak31);
            MiktarGir(h, "15.150.1005", 100);
            h.OnayaGonder();

            h.Reddet("Beton metrajı ataşmanla uyuşmuyor");
            MiktarGir(h, "15.150.1005", 95);

            Assert.Equal(HakedisDurumu.Taslak, h.Durum);
            Assert.Equal("Beton metrajı ataşmanla uyuşmuyor", h.RedNotu);
            Assert.Equal(95m, Kalem(h, "15.150.1005").KumulatifMiktar);
        }

        [Fact]
        public void Bos_Hakedis_OnayaGonderilemez()
        {
            var h = Hakedis.Olustur(AktifSozlesme(), null, Ocak1, Ocak31);

            var ex = Assert.Throws<DomainException>(() => h.OnayaGonder());
            Assert.Equal(DomainErrorCodes.HakedisBos, ex.ErrorCode);
        }

        [Fact]
        public void Onaylama_DomainEventUretir()
        {
            var h = OnayliIlkHakedis(AktifSozlesme());

            var ev = Assert.IsType<HakedisOnaylandiDomainEvent>(Assert.Single(h.DomainEvents));
            Assert.Equal(h.Id, ev.HakedisId);
            Assert.Equal(h.NetOdenecekTutar, ev.NetOdenecekTutar);
            Assert.NotNull(h.OnaylanmaTarihi);
        }

        [Fact]
        public void DonemTutarlariToplami_KurusYuvarlamasiylaBirlikte_KumulatifTutaraEsittir()
        {
            var s = Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "TS-002", "Test", Ocak1, new KesintiOranlari(0, 0.20m, 0));
            s.KalemEkle("X", "Küsuratlı kalem", "m", 100, 123.45m);
            s.Aktiflestir();

            var h1 = Hakedis.Olustur(s, null, Ocak1, Ocak31);
            MiktarGir(h1, "X", 0.333m);     // 41.10885 => 41.11
            h1.OnayaGonder(); h1.Onayla();

            var h2 = Hakedis.Olustur(s, h1, Subat1, Subat28);
            MiktarGir(h2, "X", 0.667m);     // kümülatif 82.34115 => 82.34

            Assert.Equal(41.11m, h1.BuDonemIsTutari);
            Assert.Equal(41.23m, h2.BuDonemIsTutari);
            Assert.Equal(h2.KumulatifIsTutari, h1.BuDonemIsTutari + h2.BuDonemIsTutari);
        }
    }

    public class SozlesmeTests
    {
        private static Sozlesme TaslakSozlesme() =>
            Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "TS-001", "Kaba inşaat",
                new DateOnly(2026, 1, 1), new KesintiOranlari(0.05m, 0.20m, 0.40m));

        [Fact]
        public void TaslakSozlesmeye_HakedisYapilamaz()
        {
            var s = TaslakSozlesme();
            s.KalemEkle("15.150.1005", "C30 beton", "m³", 100, 3_200);

            var ex = Assert.Throws<DomainException>(() => Hakedis.Olustur(s, null, new(2026, 1, 1), new(2026, 1, 31)));
            Assert.Equal(DomainErrorCodes.SozlesmeAktifDegil, ex.ErrorCode);
        }

        [Fact]
        public void AktifSozlesmeye_KalemEklenemez()
        {
            var s = TaslakSozlesme();
            s.KalemEkle("15.150.1005", "C30 beton", "m³", 100, 3_200);
            s.Aktiflestir();

            var ex = Assert.Throws<DomainException>(() => s.KalemEkle("15.160.1003", "Demir", "ton", 10, 32_000));
            Assert.Equal(DomainErrorCodes.SozlesmeTaslakDegil, ex.ErrorCode);
        }

        [Fact]
        public void AyniPozNo_IkiKezEklenemez()
        {
            var s = TaslakSozlesme();
            s.KalemEkle("15.150.1005", "C30 beton", "m³", 100, 3_200);

            var ex = Assert.Throws<DomainException>(() => s.KalemEkle(" 15.150.1005 ", "Tekrar", "m³", 5, 3_200));
            Assert.Equal(DomainErrorCodes.PozNoTekrar, ex.ErrorCode);
        }

        [Fact]
        public void KalemsizSozlesme_Aktiflestirilemez()
        {
            var ex = Assert.Throws<DomainException>(TaslakSozlesme().Aktiflestir);
            Assert.Equal(DomainErrorCodes.SozlesmeKalemiYok, ex.ErrorCode);
        }

        [Fact]
        public void SozlesmeBedeli_KalemTutarlarininToplamidir()
        {
            var s = TaslakSozlesme();
            s.KalemEkle("15.150.1005", "C30 beton", "m³", 400, 3_200);
            s.KalemEkle("15.160.1003", "Demir", "ton", 50, 32_000);

            Assert.Equal(2_880_000m, s.SozlesmeBedeli);
        }
    }
}
