using BuildingBlocks.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace ProgressPayment.UnitTests;

/// <summary>
/// Beklenen değerler: F01–F03 hakedis.org'un yayımlanmış örneği (Pn'ler ve ödenek dilimleri), diğerleri elle hesap.
/// Kaynak: https://www.hakedis.org/yapim-islerinde-fiyat-farki-hesabi-nasil-hesaplanir
/// </summary>
public class FiyatFarkiTestleri
{
    private static readonly DateOnly Ocak = new(2026, 1, 1), Subat = new(2026, 2, 1), Mart = new(2026, 3, 1), Nisan = new(2026, 4, 1);

    // Tek endeksli ayar: temel endeks 1 olduğundan endeks değeri doğrudan Pn'dir.
    private static readonly FiyatFarkiAyari TekEndeks = new(Ocak, 0.90m, [new(GirdiGrubu.DigerMalzeme, "X", 1m)]);

    private static readonly IsProgramiAyi[] Program = [new(Subat, 1_250_000), new(Mart, 1_150_000), new(Nisan, 1_350_000)];

    private static EndeksOku Endeks(params (DateOnly Ay, decimal Deger)[] degerler) =>
        (_, ay) => ay == Ocak ? 1m : degerler.Where(d => d.Ay == ay).Select(d => (decimal?)d.Deger).FirstOrDefault();

    private static readonly EndeksOku Ornek = Endeks((Subat, 1.012564m), (Mart, 1.017358m), (Nisan, 1.020475m));

    [Fact]
    public void F01_programa_uygun_donem()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 0, 950_000, 0, Subat, Ornek);
        Assert.Equal(10_742.22m, s.Toplam);
    }

    [Fact]
    public void F02_program_gerisindeki_is_dusuk_endeksle_hesaplanir()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 950_000, 1_947_000, 0, Mart, Ornek);
        Assert.Equal([(Subat, 300_000m, 3_392.28m), (Mart, 697_000m, 10_888.67m)], s.Dilimler.Select(d => (d.PlanAyi, d.IsTutari, d.Tutar)));
        Assert.Equal(14_280.95m, s.Toplam);
    }

    [Fact]
    public void F03_ucuncu_donem()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 1_947_000, 3_750_000, 0, Nisan, Ornek);
        // Kaynak ikinci dilimi 24.877,13 olarak kesmiş; 24.877,125 bizde sıfırdan uzağa yuvarlanır, sonuç aynı.
        Assert.Equal([(Mart, 453_000m, 7_076.86m), (Nisan, 1_350_000m, 24_877.13m)], s.Dilimler.Select(d => (d.PlanAyi, d.IsTutari, d.Tutar)));
        Assert.Equal(31_953.99m, s.Toplam);
    }

    [Fact]
    public void F04_plan_ayinin_endeksi_yuksekse_uygulama_ayi_kullanilir()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 0, 1_000_000, 0, Mart, Endeks((Subat, 1.10m), (Mart, 1.05m)));
        var d = Assert.Single(s.Dilimler);
        Assert.Equal((Subat, Mart, 1.05m, 45_000m), (d.PlanAyi, d.EndeksAyi, d.Pn, d.Tutar));
    }

    [Fact]
    public void F05_program_ilerisindeki_is_yapildigi_ayla_hesaplanir()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 0, 2_000_000, 0, Subat, Ornek);
        var d = Assert.Single(s.Dilimler);
        Assert.Equal((Subat, 2_000_000m), (d.EndeksAyi, d.IsTutari));
    }

    [Fact]
    public void F06_avans_mahsubu_Andan_duser_Pn_birden_kucukse_dusmez()
    {
        // (1.000.000 − 300.000) × 0,90 × 0,10 = 63.000
        Assert.Equal(63_000m, FiyatFarkiHesaplayici.Hesapla(TekEndeks, [], 0, 1_000_000, 300_000, Subat, Endeks((Subat, 1.10m))).Toplam);
        // 1.000.000 × 0,90 × (−0,10) = −90.000 (md. 6/6: avans düşülmez)
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, [], 0, 1_000_000, 300_000, Subat, Endeks((Subat, 0.90m)));
        Assert.Equal((-90_000m, 0m), (s.Toplam, s.Dilimler[0].DusulenAvans));
    }

    [Fact]
    public void F07_avans_dilimlere_bolunur_ve_toplami_korunur()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 950_000, 1_947_000, 100_000.01m, Mart, Ornek);
        Assert.Equal(100_000.01m, s.Dilimler.Sum(d => d.DusulenAvans));
    }

    [Fact]
    public void F08_cok_bilesenli_Pn()
    {
        var ayar = new FiyatFarkiAyari(Ocak, 0.90m,
        [
            new(GirdiGrubu.Iscilik, "TUFE", 0.28m), new(GirdiGrubu.Mineral, "YIUFE-23", 0.22m), new(GirdiGrubu.DemirCelik, "YIUFE-24", 0.25m),
            new(GirdiGrubu.Akaryakit, "AY", 0.05m), new(GirdiGrubu.DigerMalzeme, "YIUFE", 0.15m), new(GirdiGrubu.Makine, "YIUFE-28", 0.05m)
        ]);
        var temel = new Dictionary<string, decimal> { ["TUFE"] = 3000, ["YIUFE-23"] = 5000, ["YIUFE-24"] = 6000, ["AY"] = 50, ["YIUFE"] = 4000, ["YIUFE-28"] = 2000 };
        var guncel = new Dictionary<string, decimal> { ["TUFE"] = 3150, ["YIUFE-23"] = 5200, ["YIUFE-24"] = 5700, ["AY"] = 55, ["YIUFE"] = 4100, ["YIUFE-28"] = 2050 };
        var eksik = new HashSet<string>();
        // 0,28×1,05 + 0,22×1,04 + 0,25×0,95 + 0,05×1,10 + 0,15×1,025 + 0,05×1,025 = 1,020300
        Assert.Equal(1.0203m, FiyatFarkiHesaplayici.PnHesapla(ayar, Subat, (k, ay) => ay == Ocak ? temel[k] : guncel[k], eksik));
        Assert.Empty(eksik);
    }

    [Fact]
    public void F09_eksik_endekste_tutar_uydurulmaz()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 950_000, 1_947_000, 0, Mart, Endeks((Subat, 1.01m)));
        Assert.False(s.Hesaplandi);
        Assert.Equal(["X 2026-03"], s.EksikEndeksler);
        Assert.Equal(0, s.Toplam);
    }

    [Fact]
    public void F10_duzeltme_hakedisi_uygulama_ayiyla_eksi_fark_verir()
    {
        var s = FiyatFarkiHesaplayici.Hesapla(TekEndeks, Program, 1_000_000, 900_000, 0, Nisan, Endeks((Nisan, 1.10m)));
        Assert.Equal(-9_000m, s.Toplam);
    }

    [Fact]
    public void Katsayi_toplami_bir_olmali()
    {
        var ex = Assert.Throws<DomainException>(() => new FiyatFarkiAyari(Ocak, 0.9m, [new(GirdiGrubu.Iscilik, "TUFE", 0.5m)]));
        Assert.Equal(DomainErrorCodes.FiyatFarkiKatsayiToplami, ex.ErrorCode);
    }

    [Fact]
    public void G18_kamu_icmalinde_fiyat_farki_matraha_girer_ve_ayri_teminat_kesilir()
    {
        // C 1.000.000, F 50.000 → G 1.050.000; KDV 210.000; stopaj 52.500; damga 9.954; tevkifat 84.000; teminat 30.000 + 3.000
        var i = HakedisHesaplayici.Hesapla(new(HesapProfili.Kamu(), 0, 1_000_000, 10_000_000, FiyatFarkiTutari: 50_000));
        Assert.Equal((1_260_000m, 52_500m, 9_954m, 84_000m, 30_000m, 3_000m),
            (i.TahakkukTutari, i.StopajTutari, i.DamgaVergisi, i.TevkifEdilenKdv, i.TeminatKesintisi, i.FiyatFarkiTeminati));
        Assert.Equal(1_080_546m, i.NetOdenecekTutar);
        Assert.Equal(["A", "B", "C", "F", "G", "D", "E"], i.Satirlar.Take(7).Select(s => s.Kod));
        Assert.Equal(i.ToplamKesinti, i.Satirlar.Where(s => s.Tur == IcmalSatirTuru.Kesinti).Sum(s => s.Tutar));
    }

    [Fact]
    public void G19_is_artisi_ve_fiyat_farki_tevkifat_esigini_astirabilir()
    {
        var p = HesapProfili.Ozel();
        Assert.False(HakedisHesaplayici.Hesapla(new(p, 0, 100_000, 4_000_000)).TevkifatUygulandi);
        Assert.True(HakedisHesaplayici.Hesapla(new(p, 0, 100_000, 4_000_000, GuncelSozlesmeBedeli: 4_166_667)).TevkifatUygulandi);
        Assert.True(HakedisHesaplayici.Hesapla(new(p, 0, 100_000, 4_000_000, FiyatFarkiTutari: 66_667, OncekiFiyatFarki: 100_000)).TevkifatUygulandi);
    }
}
