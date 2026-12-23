using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace ProgressPayment.UnitTests;

/// <summary>Faz 6: kesin hakediş, teminat iadesi, ödeme vadesi ve ödeme öncesi belgeler.</summary>
public class KapanisTestleri
{
    private static readonly DateOnly Gun = new(2026, 6, 1);
    private static string Kod(Action a) => Assert.ThrowsAny<DomainException>(a).ErrorCode;

    /// <summary>100 m³ × 10.000 = 1.000.000</summary>
    private static Sozlesme AktifSozlesme(HesapProfili profil)
    {
        var s = Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "S-1", "İş", new(2026, 1, 1), profil);
        s.KalemEkle("15.150.1006", "Beton", "m³", 100, 10_000);
        s.Aktiflestir();
        return s;
    }

    private static Hakedis Onayli(Sozlesme s, Hakedis? onceki, int ay, decimal kumulatif, bool kesin = false)
    {
        var h = Hakedis.Olustur(s, onceki, new(2026, ay, 1), new(2026, ay, 28), kesin);
        h.KumulatifMiktarGir(h.Kalemler.Single().Id, kumulatif);
        h.OnayaGonder();
        h.Onayla();
        return h;
    }

    // ------------------------------------------------------------ Kesin hakediş

    [Fact]
    public void Ozelde_kesin_hakedis_gecici_kabul_ister_ve_sozlesmeyi_kapatir()
    {
        var s = AktifSozlesme(HesapProfili.Ozel());
        var h1 = Onayli(s, null, 1, 100);
        Assert.Equal(DomainErrorCodes.KesinHakedisKosuluEksik, Kod(() => Hakedis.Olustur(s, h1, new(2026, 2, 1), new(2026, 2, 28), kesin: true)));

        s.KabulTarihleriBelirle(new(new(2026, 2, 10), null, null, null));
        var kesin = Onayli(s, h1, 3, 100, kesin: true); // yeni iş olmadan da onaya gider
        Assert.Equal(0, kesin.NetOdenecekTutar);
        Assert.Equal(DomainErrorCodes.SozlesmeKapandi, Kod(() => Hakedis.Olustur(s, kesin, new(2026, 4, 1), new(2026, 4, 30))));
    }

    [Fact]
    public void Kamuda_kesin_hakedis_kesin_hesap_ve_kesin_kabul_ister_teminat_kesmez_avansi_kapatir()
    {
        // Avans 300.000: 60 birimde mahsup = 600.000 × 0,3 × 1,5 = 270.000, kalan 30.000
        var s = AktifSozlesme(HesapProfili.Kamu(avansTutari: 300_000));
        var h1 = Onayli(s, null, 1, 60);
        Assert.Equal((270_000m, 30_000m), (h1.Icmal.AvansMahsubu, h1.Icmal.AvansKalanBakiye));

        s.KabulTarihleriBelirle(new(new(2026, 2, 1), new(2026, 3, 1), null, null));
        Assert.False(s.KesinHakedisAcilabilir);
        s.KabulTarihleriBelirle(new(new(2026, 2, 1), new(2026, 3, 1), null, new(2026, 3, 1)));

        var icmal = Onayli(s, h1, 4, 61, kesin: true).Icmal;
        Assert.Equal((30_000m, 0m, 0m), (icmal.AvansMahsubu, icmal.AvansKalanBakiye, icmal.TeminatKesintisi));
        Assert.Contains(icmal.Uyarilar, u => u.Contains("teminat kesilmedi"));
    }

    [Fact]
    public void Kabul_tarihlerinin_sirasi_korunur()
    {
        var s = AktifSozlesme(HesapProfili.Ozel());
        Assert.Equal(DomainErrorCodes.KabulTarihleriGecersiz, Kod(() => s.KabulTarihleriBelirle(new(new(2025, 12, 31), null, null, null))));
        Assert.Equal(DomainErrorCodes.KabulTarihleriGecersiz, Kod(() => s.KabulTarihleriBelirle(new(null, null, null, Gun))));
        Assert.Equal(DomainErrorCodes.KabulTarihleriGecersiz, Kod(() => s.KabulTarihleriBelirle(new(Gun, null, null, Gun.AddDays(-1)))));
        var taslak = Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "S-2", "İş", new(2026, 1, 1), HesapProfili.Ozel());
        Assert.Equal(DomainErrorCodes.SozlesmeAktifDegil, Kod(() => taslak.KabulTarihleriBelirle(new(Gun, null, null, null))));
    }

    // ------------------------------------------------------------ Teminat defteri

    private static HakedisIcmali Icmal(HesapProfili profil, decimal onceki, decimal kumulatif, decimal? fiyatFarki = null) =>
        HakedisHesaplayici.Hesapla(new(profil, onceki, kumulatif, 1_000_000, FiyatFarkiTutari: fiyatFarki));

    [Fact]
    public void Ozel_teminat_yarisi_gecici_yarisi_kesin_kabulde_serbest_kalir()
    {
        var profil = HesapProfili.Ozel();
        var icmal = Icmal(profil, 0, 100_000.10m);
        var kesilen = icmal.TeminatKesintisi;
        Assert.True(kesilen > 0);
        TeminatSatiri Defter(KabulTarihleri k, params (TeminatTuru, decimal)[] iade) =>
            TeminatDefteri.Hesapla(HesapModu.Ozel, OdemeKosullari.Varsayilan(HesapModu.Ozel), k, [icmal], iade).Single();

        Assert.Equal(0, Defter(new(null, null, null, null)).IadeEdilebilir);
        var yari = Defter(new(Gun, null, null, null));
        Assert.Equal(Math.Round(kesilen / 2, 2, MidpointRounding.AwayFromZero), yari.IadeEdilebilir);
        Assert.Contains("kesin kabul", yari.Bekleyen);
        var son = Defter(new(Gun, null, null, Gun), (TeminatTuru.Hakedis, yari.IadeEdilebilir));
        Assert.Equal((kesilen - yari.IadeEdilebilir, son.IadeEdilebilir, null), (son.Bakiye, son.IadeEdilebilir, son.Bekleyen));
        Assert.Equal(0, Defter(new(Gun, null, null, Gun), (TeminatTuru.Hakedis, kesilen)).Bakiye);
    }

    [Fact]
    public void Kamu_teminati_kesin_hesapta_fiyat_farki_teminati_kabullerde_ve_sgk_belgesiyle_serbest_kalir()
    {
        var profil = HesapProfili.Kamu(); // %3 ve fiyat farkında %6
        var icmal = Icmal(profil, 0, 1_000_000, fiyatFarki: 50_000);
        (decimal, decimal) Serbest(KabulTarihleri k)
        {
            var d = TeminatDefteri.Hesapla(HesapModu.Kamu, OdemeKosullari.Varsayilan(HesapModu.Kamu), k, [icmal], []);
            return (d.Single(x => x.Tur == TeminatTuru.Hakedis).Serbest, d.Single(x => x.Tur == TeminatTuru.FiyatFarki).Serbest);
        }

        Assert.Equal((0m, 0m), Serbest(new(Gun, null, null, null)));
        Assert.Equal((0m, 1_500m), Serbest(new(Gun, null, Gun, null)));
        Assert.Equal((30_000m, 1_500m), Serbest(new(Gun, Gun, Gun, null)));
        Assert.Equal((30_000m, 0m), Serbest(new(Gun, Gun, null, Gun))); // SGK belgesi yoksa fiyat farkı teminatı bekler
        Assert.Equal((30_000m, 3_000m), Serbest(new(Gun, Gun, Gun, Gun)));
    }

    [Fact]
    public void Iadesi_gelmeyen_teminat_iade_edilemez()
    {
        TeminatSatiri[] defter = [new(TeminatTuru.Hakedis, 1000, 500, 200, null)];
        Assert.Equal(DomainErrorCodes.TeminatIadesiFazla, Kod(() => _ = new TeminatIadesi(Guid.NewGuid(), 1, TeminatTuru.Hakedis, 300.01m, Gun, null, defter)));
        Assert.Equal(DomainErrorCodes.TeminatIadesiFazla, Kod(() => _ = new TeminatIadesi(Guid.NewGuid(), 1, TeminatTuru.FiyatFarki, 1, Gun, null, defter)));
        Assert.Equal(300, new TeminatIadesi(Guid.NewGuid(), 2, TeminatTuru.Hakedis, 300, Gun, " ", defter).Tutar);
    }

    // ------------------------------------------------------------ Vade

    [Theory]
    [InlineData(HesapModu.Ozel, null, null, null)]                                 // fatura yok: vade başlamadı
    [InlineData(HesapModu.Ozel, "2026-06-10", null, "2026-07-10")]                 // faturadan 30 gün
    [InlineData(HesapModu.Ozel, "2026-05-20", null, "2026-07-01")]                 // fatura onaydan önce: onaydan 30 gün
    [InlineData(HesapModu.Kamu, null, null, "2026-07-16")]                         // onay + 30 + 15
    [InlineData(HesapModu.Kamu, "2026-06-10", "2026-06-15", "2026-06-30")]         // tahakkuk + 15
    public void Son_odeme_gunu(HesapModu mod, string? fatura, string? tahakkuk, string? beklenen)
    {
        static DateOnly? T(string? s) => s is null ? null : DateOnly.Parse(s);
        Assert.Equal(T(beklenen), OdemeVadesi.Hesapla(mod, OdemeKosullari.Varsayilan(mod).VadeGun, Gun, T(fatura), T(tahakkuk)).SonGun);
    }

    // ------------------------------------------------------------ Ödeme

    [Fact]
    public void Belge_eksikse_odeme_yapilamaz_vergi_belgesi_on_bes_gun_gecerlidir()
    {
        var s = AktifSozlesme(HesapProfili.Kamu());
        var h = Onayli(s, null, 1, 10);
        var takip = new OdemeTakibi(h);
        var aranan = s.OdemeKosullari.Belgeler;
        Assert.Equal(aranan, takip.EksikBelgeler(aranan, Gun));
        Assert.Equal(DomainErrorCodes.OdemeOnKosuluEksik, Kod(() => takip.OdemeEkle(h.NetOdenecekTutar, aranan, Gun, 1, null)));

        takip.BelgeleriBelirle("F-1", Gun, null, [new(OdemeBelgesi.SgkBorcuYoktur, Gun), new(OdemeBelgesi.VergiBorcuYoktur, Gun)]);
        Assert.Empty(takip.EksikBelgeler(aranan, Gun.AddDays(15)));
        Assert.Equal([OdemeBelgesi.VergiBorcuYoktur], takip.EksikBelgeler(aranan, Gun.AddDays(16)));
    }

    [Fact]
    public void Kismi_odemeler_kalani_asamaz()
    {
        var h = Onayli(AktifSozlesme(HesapProfili.Ozel()), null, 1, 10);
        var takip = new OdemeTakibi(h);
        var ilk = takip.OdemeEkle(1000, [], Gun, 600, null);
        Assert.Equal(DomainErrorCodes.OdemeKalaniAsiyor, Kod(() => takip.OdemeEkle(1000, [], Gun, 400.01m, null)));
        Assert.Equal(DomainErrorCodes.GecersizDeger, Kod(() => takip.OdemeEkle(1000, [], Gun, 0.001m, null)));
        takip.OdemeEkle(1000, [], Gun, 400, null);
        Assert.Equal(OdemeDurumu.Odendi, OdemeTakibi.Durum(1000, takip.OdenenTutar));
        takip.OdemeSil(ilk.Id);
        Assert.Equal(OdemeDurumu.KismiOdendi, OdemeTakibi.Durum(1000, takip.OdenenTutar));
        Assert.Equal(OdemeDurumu.OdemeYok, OdemeTakibi.Durum(-5, 0));
    }

    [Fact]
    public void Onaysiz_hakediste_odeme_takibi_acilmaz()
    {
        var s = AktifSozlesme(HesapProfili.Ozel());
        Assert.Equal(DomainErrorCodes.HakedisDurumGecersiz, Kod(() => _ = new OdemeTakibi(Hakedis.Olustur(s, null, new(2026, 1, 1), new(2026, 1, 31)))));
    }
}
