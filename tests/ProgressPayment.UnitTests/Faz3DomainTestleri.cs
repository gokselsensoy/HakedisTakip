using BuildingBlocks.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace ProgressPayment.UnitTests;

public class Faz3DomainTestleri
{
    private static readonly Dictionary<Guid, decimal> HicYapilmadi = [];

    /// <summary>100 m³ × 1.000 + 50 ton × 20.000 = 1.100.000</summary>
    private static Sozlesme AktifSozlesme(HesapProfili? profil = null, params OnayAsamasi[] asamalar)
    {
        var s = Sozlesme.Olustur(Guid.NewGuid(), Guid.NewGuid(), "S-1", "Kaba yapı", new(2026, 1, 1), profil ?? HesapProfili.Kamu());
        s.KalemEkle("15.150.1006", "Beton", "m³", 100, 1000);
        s.KalemEkle("15.160.1003", "Demir", "ton", 50, 20_000);
        if (asamalar.Length > 0) s.OnayAsamalariBelirle(asamalar);
        s.Aktiflestir();
        return s;
    }

    private static IsDegisikligi Degisiklik(Sozlesme s, params (string Poz, decimal Miktar, decimal Fiyat)[] satirlar)
    {
        var d = new IsDegisikligi(s.Id, 1, new(2026, 3, 1), "Proje değişikliği");
        foreach (var (poz, miktar, fiyat) in satirlar) d.SatirEkle(poz, "Tanım", "m³", miktar, fiyat);
        return d;
    }

    private static string Kod(Action a) => Assert.ThrowsAny<DomainException>(a).ErrorCode;

    // ------------------------------------------------------------ İş değişikliği

    [Fact]
    public void Is_artisi_miktari_ve_guncel_bedeli_degistirir_ilk_bedeli_degistirmez()
    {
        var s = AktifSozlesme();
        var d = Degisiklik(s, ("15.150.1006", 20, 1000), ("YENI-01", 10, 5000));
        s.DegisiklikUygula(d, HicYapilmadi);

        Assert.Equal((1_170_000m, 1_100_000m), (s.SozlesmeBedeli, s.IlkSozlesmeBedeli));
        Assert.Equal(IsDegisikligiDurumu.Onaylandi, d.Durum);
        Assert.Equal(DomainErrorCodes.IsDegisikligiKilitli, Kod(() => s.DegisiklikUygula(d, HicYapilmadi))); // ikinci kez uygulanamaz
    }

    [Theory]
    [InlineData(220, true)]  // tam %20
    [InlineData(221, false)]
    public void Kamuda_yuzde_yirmi_siniri(decimal beton, bool gecerli)
    {
        var s = AktifSozlesme();
        var d = Degisiklik(s, ("15.150.1006", beton, 1000));
        if (gecerli) s.DegisiklikUygula(d, HicYapilmadi);
        else Assert.Equal(DomainErrorCodes.IsArtisiLimiti, Kod(() => s.DegisiklikUygula(d, HicYapilmadi)));
    }

    [Fact]
    public void Ozel_sozlesmede_sinir_yok()
    {
        var s = AktifSozlesme(HesapProfili.Ozel());
        s.DegisiklikUygula(Degisiklik(s, ("15.150.1006", 5000, 1000)), HicYapilmadi);
        Assert.Equal(6_100_000m, s.SozlesmeBedeli);
    }

    [Fact]
    public void Gecersiz_degisiklikler_reddedilir()
    {
        var s = AktifSozlesme();
        Assert.Equal(DomainErrorCodes.PozFiyatiUyusmuyor, Kod(() => s.DegisiklikUygula(Degisiklik(s, ("15.150.1006", 1, 999)), HicYapilmadi)));
        Assert.Equal(DomainErrorCodes.YeniPozFiyatiYok, Kod(() => s.DegisiklikUygula(Degisiklik(s, ("YENI", 1, 0)), HicYapilmadi)));
        Assert.Equal(DomainErrorCodes.IsDegisikligiBos, Kod(() => s.DegisiklikUygula(Degisiklik(s), HicYapilmadi)));
        var beton = s.Kalemler.First();
        Assert.Equal(DomainErrorCodes.EksilisYapilanIsiAsiyor,
            Kod(() => s.DegisiklikUygula(Degisiklik(s, ("15.150.1006", -50, 1000)), new Dictionary<Guid, decimal> { [beton.Id] = 60 })));
    }

    [Fact]
    public void Taslak_hakedis_onaylanan_degisikligi_gorur()
    {
        var s = AktifSozlesme();
        var h = Hakedis.Olustur(s, null, new(2026, 1, 1), new(2026, 1, 31));
        var beton = h.Kalemler.First();
        Assert.Equal(DomainErrorCodes.SozlesmeMiktariAsildi, Kod(() => h.KumulatifMiktarGir(beton.Id, 120)));

        s.DegisiklikUygula(Degisiklik(s, ("15.150.1006", 20, 1000), ("YENI-01", 10, 5000)), HicYapilmadi);
        h.SozlesmeyiYansit(s);
        h.KumulatifMiktarGir(beton.Id, 120);

        Assert.Equal(3, h.Kalemler.Count);
        Assert.Equal((120_000m, 1_100_000m, 1_170_000m), (h.BuDonemIsTutari, h.IlkSozlesmeBedeli, h.GuncelSozlesmeBedeli!.Value));
    }

    // ------------------------------------------------------------ Onay zinciri

    private static Onaylayan Kisi(params OnayAsamasi[] asamalar) => new(Guid.NewGuid(), "Kişi", asamalar);

    [Fact]
    public void Dort_asama_sirayla_onaylanir_ve_son_asamada_kilitlenir()
    {
        var hepsi = Enum.GetValues<OnayAsamasi>();
        var h = Hakedis.Olustur(AktifSozlesme(null, hepsi), null, new(2026, 1, 1), new(2026, 1, 31));
        h.KumulatifMiktarGir(h.Kalemler.First().Id, 10);
        h.OnayaGonder(Kisi());

        Assert.Equal(DomainErrorCodes.OnayYetkisiYok, Kod(() => h.Onayla(Kisi(OnayAsamasi.Finans)))); // sırası değil
        foreach (var asama in hepsi)
        {
            Assert.Equal((HakedisDurumu.Onayda, asama), (h.Durum, h.BekleyenAsama!.Value));
            h.Onayla(Kisi(asama));
        }
        Assert.Equal((HakedisDurumu.Onaylandi, null), (h.Durum, h.BekleyenAsama));
        Assert.Single(h.DomainEvents); // onay olayı yalnız son aşamada
        Assert.Equal(5, h.OnayKayitlari.Count);
    }

    [Fact]
    public void Red_zinciri_basa_alir_kayitlar_kalir()
    {
        var h = Hakedis.Olustur(AktifSozlesme(null, OnayAsamasi.Saha, OnayAsamasi.Finans), null, new(2026, 1, 1), new(2026, 1, 31));
        h.KumulatifMiktarGir(h.Kalemler.First().Id, 10);
        h.OnayaGonder();
        h.Onayla(Kisi(OnayAsamasi.Saha));
        Assert.Equal(DomainErrorCodes.OnayYetkisiYok, Kod(() => h.Reddet("Olmaz", Kisi(OnayAsamasi.Saha))));
        h.Reddet("Fatura eksik", Kisi(OnayAsamasi.Finans));
        Assert.Equal(HakedisDurumu.Taslak, h.Durum);
        h.OnayaGonder();
        Assert.Equal(OnayAsamasi.Saha, h.BekleyenAsama);
        Assert.Equal([1, 2, 3, 4], h.OnayKayitlari.Select(k => k.Sira));
    }

    // ------------------------------------------------------------ Metraj

    [Fact]
    public void Metraj_toplami_bu_donem_miktari_olur_minha_duser()
    {
        var h = Hakedis.Olustur(AktifSozlesme(), null, new(2026, 1, 1), new(2026, 1, 31));
        var beton = h.Kalemler.First();
        MetrajGirdisi Satir(string ad, decimal adet, decimal? en, decimal? boy, decimal? y, bool minha = false) => new(ad, adet, en, boy, y, minha, MetrajKaynagi.Elle, null);

        h.MetrajKaydet(beton.Id, [Satir("Kolon", 12, 0.40m, 0.60m, 3m), Satir("Boşluk", 1, 0.5m, 0.5m, 0.4m, true)]);
        Assert.Equal(8.54m, beton.KumulatifMiktar); // 8,64 − 0,10
        Assert.Equal(DomainErrorCodes.MetrajliKalem, Kod(() => h.KumulatifMiktarGir(beton.Id, 5)));
        Assert.Equal(DomainErrorCodes.SozlesmeMiktariAsildi, Kod(() => h.MetrajKaydet(beton.Id, [Satir("Çok", 101, null, null, null)])));
        Assert.Equal(2, h.MetrajSatirlari.Count); // reddedilen giriş eskisini silmez

        h.MetrajKaydet(beton.Id, []);
        Assert.Equal(0, beton.KumulatifMiktar);
    }
}
