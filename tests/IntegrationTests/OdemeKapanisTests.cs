using BuildingBlocks.Application.Security;
using ClosedXML.Excel;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using WebApi.Services;

namespace IntegrationTests;

/// <summary>Faz 6: ödeme takibi, kesin hakediş, teminat iadesi, e-fatura taslağı ve ödeme raporu.</summary>
[Collection(PlatformCollection.Name)]
public class OdemeKapanisTests(PlatformFixture platform)
{
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    private static decimal D(JsonElement e, string name) => e.GetProperty(name).GetDecimal();
    private static string S(JsonElement e, string name) => e.GetProperty(name).ToString();
    private static string Bugun => DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); // saat diliminden bağımsız geçmiş gün

    private static async Task Hata(HttpStatusCode status, string kod, Task<HttpResponseMessage> istek)
    {
        var yanit = await istek;
        var govde = await yanit.Content.ReadAsStringAsync();
        Assert.True(status == yanit.StatusCode, $"{yanit.StatusCode}: {govde}");
        Assert.Contains(kod, govde);
    }

    private static object TumBelgeler(string gun) => new
    {
        faturaNo = "ABC2026000000001", faturaTarihi = gun,
        belgeler = new[] { new { belge = "SgkBildirgesi", tarih = gun }, new { belge = "UcretBordrosu", tarih = gun } }
    };

    private static async Task Onayla(ApiClient c, Guid hakedis)
    {
        await c.PostAsync($"/api/hakedisler/{hakedis}/onaya-gonder");
        await c.PostAsync($"/api/hakedisler/{hakedis}/onayla");
    }

    /// <summary>Faz 6'nın bitti tanımı: sözleşme → hakediş → ödeme → geçici kabul → kesin hakediş → teminat iadesi.</summary>
    [Fact]
    public async Task Bir_sozlesme_ilk_hakedisten_kesin_hakedise_ve_teminat_iadesine_kadar_kapanir()
    {
        var c = await platform.RegisterCompanyAsync("Kapanış A.Ş.");
        var s = await c.CreateScenarioAsync(); // 100 m³ × 1.000 ₺, tevkifat 4/10, teminat %5
        var (odeme, sozlesme) = ($"/api/hakedisler/{s.Payment}/odeme", $"/api/sozlesmeler/{s.Contract}");

        await Hata(HttpStatusCode.BadRequest, "HAKEDIS_DURUM_GECERSIZ", c.Http.GetAsync(odeme)); // onaysız hakediş ödenmez
        await Onayla(c, s.Payment);

        // 100.000 + 20.000 KDV − 8.000 tevkifat − 5.000 teminat
        var dosya = await c.GetAsync(odeme);
        Assert.Equal((107_000m, "Bekliyor"), (D(dosya.GetProperty("ozet"), "odenecek"), S(dosya.GetProperty("ozet"), "durum")));
        Assert.Equal(3, dosya.GetProperty("ozet").GetProperty("eksikBelgeler").GetArrayLength());
        await Hata(HttpStatusCode.BadRequest, "ODEME_ON_KOSULU_EKSIK", c.Http.PostAsJsonAsync($"{odeme}/kayitlar", new { tarih = Bugun, tutar = 1000 }));

        await c.PutAsync($"{odeme}/belgeler", TumBelgeler(Bugun));
        await c.PostAsync($"{odeme}/kayitlar", new { tarih = Bugun, tutar = 60_000, aciklama = "1. taksit" });
        await Hata(HttpStatusCode.BadRequest, "ODEME_KALANI_ASIYOR", c.Http.PostAsJsonAsync($"{odeme}/kayitlar", new { tarih = Bugun, tutar = 47_000.01m }));
        await c.PostAsync($"{odeme}/kayitlar", new { tarih = Bugun, tutar = 47_000 });
        Assert.Equal("Odendi", S((await c.GetAsync(odeme)).GetProperty("ozet"), "durum"));

        // Geçici kabul olmadan ne kesin hakediş ne iade
        object KesinIstek() => new { sozlesmeId = s.Contract, donemBaslangic = "2026-02-01", donemBitis = "2026-02-28", kesin = true };
        await Hata(HttpStatusCode.BadRequest, "KESIN_HAKEDIS_KOSULU_EKSIK", c.Http.PostAsJsonAsync("/api/hakedisler", KesinIstek()));
        await Hata(HttpStatusCode.BadRequest, "TEMINAT_IADESI_FAZLA", c.Http.PostAsJsonAsync($"{sozlesme}/teminat-iadeleri", new { tur = "Hakedis", tutar = 1, tarih = Bugun }));

        await c.PutAsync($"{sozlesme}/kabul-tarihleri", new { geciciKabul = "2026-02-05" });
        await c.PostAsync($"{sozlesme}/teminat-iadeleri", new { tur = "Hakedis", tutar = 2_500, tarih = Bugun, aciklama = "Geçici kabul" });
        await Hata(HttpStatusCode.BadRequest, "TEMINAT_IADESI_FAZLA", c.Http.PostAsJsonAsync($"{sozlesme}/teminat-iadeleri", new { tur = "Hakedis", tutar = 0.01m, tarih = Bugun }));
        await Hata(HttpStatusCode.BadRequest, "KABUL_TARIHI_KULLANILDI", c.Http.PutAsJsonAsync($"{sozlesme}/kabul-tarihleri", new { }));

        var kesin = await c.CreateAsync("/api/hakedisler", KesinIstek());
        await Onayla(c, kesin);
        Assert.True((await c.GetAsync($"/api/hakedisler/{kesin}")).GetProperty("kesin").GetBoolean());
        using (var excel = new XLWorkbook(new MemoryStream(await c.Http.GetByteArrayAsync($"/api/hakedisler/{kesin}/rapor?format=Excel"))))
            Assert.Equal("KESİN HAKEDİŞ RAPORU", excel.Worksheet(1).Cell(1, 1).GetString());
        await Hata(HttpStatusCode.BadRequest, "SOZLESME_KAPANDI", c.Http.PostAsJsonAsync("/api/hakedisler",
            new { sozlesmeId = s.Contract, donemBaslangic = "2026-03-01", donemBitis = "2026-03-31" }));

        await c.PutAsync($"{sozlesme}/kabul-tarihleri", new { geciciKabul = "2026-02-05", kesinKabul = "2026-06-05" });
        await c.PostAsync($"{sozlesme}/teminat-iadeleri", new { tur = "Hakedis", tutar = 2_500, tarih = Bugun, aciklama = "Kesin kabul" });

        var kapanis = await c.GetAsync($"{sozlesme}/kapanis");
        Assert.True(kapanis.GetProperty("kapandi").GetBoolean());
        Assert.Equal((5_000m, 5_000m, 0m), (D(kapanis.GetProperty("teminatlar")[0], "kesilen"), D(kapanis.GetProperty("teminatlar")[0], "iadeEdilen"), D(kapanis.GetProperty("teminatlar")[0], "bakiye")));

        var proje = (await c.GetAsync("/api/odemeler")).GetProperty("projeler")[0];
        Assert.Equal((107_000m, 107_000m, 0m, 0m), (D(proje, "odenecek"), D(proje, "odenen"), D(proje, "bekleyen"), D(proje, "teminatBakiyesi")));
        Assert.True((await c.GetAsync("/api/denetim/dogrula")).GetProperty("gecerli").GetBoolean());
    }

    [Fact]
    public async Task EFatura_taslagi_sema_dogrulamasindan_gecer_eksik_bilgiyi_soyler()
    {
        var c = await platform.RegisterCompanyAsync("Alıcı A.Ş.");
        var s = await c.CreateScenarioAsync();
        await Onayla(c, s.Payment);
        var url = $"/api/hakedisler/{s.Payment}/e-fatura";
        var eksik = await c.Http.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, eksik.StatusCode);
        Assert.Contains("vergi dairesi", await eksik.Content.ReadAsStringAsync());

        await c.PutAsync("/api/company", new { taxNumber = "3333333333", taxOffice = "Kadıköy", address = "Örnek Cad. 1", district = "Kadıköy", city = "İstanbul" });
        await c.PutAsync($"/api/taseronlar/{s.Contractor}", new { unvan = "Taşeron & Oğulları Ltd.", vergiDairesi = "Ümraniye", ilce = "Ümraniye", il = "İstanbul" });
        await c.PutAsync($"/api/hakedisler/{s.Payment}/odeme/belgeler", TumBelgeler("2026-02-03"));

        var xml = XDocument.Parse((await c.Http.GetStringAsync(url)).TrimStart('\uFEFF'));
        Assert.Empty(UblSema.Dogrula(xml));
        string Deger(string ad) => xml.Root!.Element(Cbc + ad)!.Value;
        Assert.Equal(("TR1.2", "TEVKIFAT", "2026-02-03", "TSL2026000000001"), (Deger("CustomizationID"), Deger("InvoiceTypeCode"), Deger("IssueDate"), Deger("ID")));
        var tevkifat = xml.Root!.Element(Cac + "WithholdingTaxTotal")!;
        Assert.Equal(("8000.00", "40", "601"), (tevkifat.Element(Cbc + "TaxAmount")!.Value, tevkifat.Descendants(Cbc + "Percent").Single().Value, tevkifat.Descendants(Cbc + "TaxTypeCode").Single().Value));
        var toplam = xml.Root.Element(Cac + "LegalMonetaryTotal")!;
        Assert.Equal(("100000.00", "120000.00", "112000.00"), (toplam.Element(Cbc + "TaxExclusiveAmount")!.Value, toplam.Element(Cbc + "TaxInclusiveAmount")!.Value, toplam.Element(Cbc + "PayableAmount")!.Value));
        Assert.Contains("TASLAK", Deger("Note"));

        // Şema gerçekten denetliyor: sıra bozulursa hata verir.
        var sira = xml.Root.Element(Cbc + "UUID")!;
        sira.Remove();
        xml.Root.Add(sira);
        Assert.NotEmpty(UblSema.Dogrula(xml));
    }

    /// <summary>Şahıs taşeron (TCKN) ve tevkifatsız fatura da şemaya uyar.</summary>
    [Fact]
    public void Sahis_ve_tevkifatsiz_fatura_semaya_uyar()
    {
        var xml = Modules.ProgressPayment.Application.Features.Odemeler.UblFaturaTaslagi.Olustur(new(
            new("Taşeron", "Ali Can Usta", "12345678901", null, "Sokak 1", "Çankaya", "Ankara"),
            new("Firma", "Alıcı A.Ş.", "3333333333", "Kadıköy", null, "Kadıköy", "İstanbul"),
            Guid.NewGuid(), 3, new(2026, 2, 3, 10, 0, 0), "Hakediş", 1000, 0.20m, 200, null, 0, 0));
        Assert.Empty(UblSema.Dogrula(xml));
        Assert.Equal(("Ali Can", "Usta"), (xml.Descendants(Cbc + "FirstName").Single().Value, xml.Descendants(Cbc + "FamilyName").Single().Value));
        Assert.Equal("SATIS", xml.Root!.Element(Cbc + "InvoiceTypeCode")!.Value);
        Assert.Empty(xml.Descendants(Cac + "WithholdingTaxTotal"));
    }

    [Fact]
    public async Task Vadesi_gecen_odeme_raporda_ve_bildirimde_gorunur_baska_firmaya_gorunmez()
    {
        var c = await platform.RegisterCompanyAsync("Vade A.Ş.");
        var diger = await platform.RegisterCompanyAsync("Diğer A.Ş.");
        var s = await c.CreateScenarioAsync();
        await Onayla(c, s.Payment);
        await c.PutAsync($"/api/hakedisler/{s.Payment}/odeme/belgeler", TumBelgeler("2026-02-03"));
        await platform.ExecuteAsync($"UPDATE progress_payment.\"Hakedisler\" SET \"OnaylanmaTarihi\" = '2026-02-01T10:00:00Z' WHERE \"Id\" = '{s.Payment}'");

        var satir = (await c.GetAsync("/api/odemeler")).GetProperty("hakedisler")[0].GetProperty("ozet");
        Assert.Equal("2026-03-05", S(satir, "sonGun")); // 3 Şubat + 30 gün
        Assert.True(satir.GetProperty("gecikmeGunu").GetInt32() > 0);
        Assert.Equal(107_000, D((await c.GetAsync("/api/odemeler")).GetProperty("projeler")[0], "geciken"));
        Assert.Empty((await diger.GetAsync("/api/odemeler")).GetProperty("hakedisler").EnumerateArray());
        foreach (var url in new[] { $"/api/hakedisler/{s.Payment}/odeme", $"/api/hakedisler/{s.Payment}/e-fatura", $"/api/sozlesmeler/{s.Contract}/kapanis" })
            Assert.Equal(HttpStatusCode.NotFound, (await diger.Http.GetAsync(url)).StatusCode);

        var firma = S(await c.GetAsync("/api/auth/me"), "companyId");
        await platform.App.Services.GetRequiredService<VadeBildirimi>().GonderAsync(CancellationToken.None);
        var mesaj = platform.Notifications.Sent.Where(n => n.Target.Contains(firma)).Select(n => n.Payload).OfType<VadeBildirimiMesaji>().Single();
        Assert.Equal((1, 107_000m, 0), (mesaj.GecikenSayisi, mesaj.GecikenTutar, mesaj.YaklasanSayisi));
    }

    [Fact]
    public async Task Odeme_ve_kabul_yetkileri_role_gore_ayrilir()
    {
        var admin = await platform.RegisterCompanyAsync("Yetki A.Ş.");
        var s = await admin.CreateScenarioAsync();
        await Onayla(admin, s.Payment);
        var teknik = await platform.InviteAsync(admin, Roles.TechnicalOffice);
        var finans = await platform.InviteAsync(admin, Roles.Finance);
        var belgeler = $"/api/hakedisler/{s.Payment}/odeme/belgeler";
        var kabul = $"/api/sozlesmeler/{s.Contract}/kabul-tarihleri";

        Assert.Equal(HttpStatusCode.Forbidden, (await teknik.Http.PutAsJsonAsync(belgeler, TumBelgeler(Bugun))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finans.Http.PutAsJsonAsync(kabul, new { geciciKabul = "2026-02-05" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finans.Http.PutAsJsonAsync("/api/company", new { })).StatusCode);
        await finans.PutAsync(belgeler, TumBelgeler(Bugun));
        await teknik.PutAsync(kabul, new { geciciKabul = "2026-02-05" });
        var yarin = DateTime.UtcNow.AddDays(3).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await Hata(HttpStatusCode.BadRequest, "VALIDATION_ERROR", admin.Http.PutAsJsonAsync(kabul, new { geciciKabul = yarin }));
    }

    /// <summary>Endeksi hiç girilmemiş dönem varken kesin hakediş gönderilemez; sonrasında farkı ödeyecek hakediş kalmaz.</summary>
    [Fact]
    public async Task Fiyat_farki_kesinlesmeden_kesin_hakedis_gonderilemez()
    {
        var c = await platform.RegisterCompanyAsync("Kesin Fark A.Ş.");
        var no = Guid.NewGuid().ToString("N")[..8];
        var proje = await c.CreateAsync("/api/projects", new { code = $"P-{no}", name = "Proje" });
        var taseron = await c.CreateAsync("/api/taseronlar", new { unvan = "Taşeron", vergiNo = "1234567890" });
        var sozlesme = await c.CreateAsync("/api/sozlesmeler", ApiClient.ContractBody(proje, taseron, $"S-{no}"));
        await c.CreateAsync($"/api/sozlesmeler/{sozlesme}/kalemler", new { pozNo = "1", tanim = "İş", birim = "m³", miktar = 100, birimFiyat = 1000 });
        await c.PutAsync($"/api/sozlesmeler/{sozlesme}/fiyat-farki", new { temelAy = "2025-12-01", bKatsayisi = 0.9, bilesenler = new[] { new { grup = "Iscilik", endeksKodu = "X", agirlik = 1 } } });
        await c.PostAsync($"/api/sozlesmeler/{sozlesme}/aktiflestir");
        var h1 = await c.CreateAsync("/api/hakedisler", new { sozlesmeId = sozlesme, donemBaslangic = "2026-01-01", donemBitis = "2026-01-31" });
        var kalem = (await c.GetAsync($"/api/hakedisler/{h1}")).GetProperty("kalemler")[0].GetProperty("id").GetGuid();
        await c.PutAsync($"/api/hakedisler/{h1}/miktarlar", new { kalemler = new[] { new { hakedisKalemiId = kalem, kumulatifMiktar = 100 } } });
        await Onayla(c, h1);
        await c.PutAsync($"/api/sozlesmeler/{sozlesme}/kabul-tarihleri", new { geciciKabul = "2026-02-05" });
        var kesin = await c.CreateAsync("/api/hakedisler", new { sozlesmeId = sozlesme, donemBaslangic = "2026-02-01", donemBitis = "2026-02-28", kesin = true });

        await Hata(HttpStatusCode.BadRequest, "KESIN_HAKEDIS_FIYAT_FARKI_EKSIK", c.Http.PostAsync($"/api/hakedisler/{kesin}/onaya-gonder", null));
        await c.PutAsync("/api/endeksler", new[] { new { kod = "X", ay = "2025-12-01", deger = 100 }, new { kod = "X", ay = "2026-01-01", deger = 110 } });
        await Onayla(c, kesin);
        Assert.Equal(9_000, D((await c.GetAsync($"/api/hakedisler/{kesin}")).GetProperty("icmal"), "fiyatFarkiTutari")); // 100.000 × 0,9 × 0,10
    }

    /// <summary>Aynı anda girilen iki ödeme kalan tutarı aşamaz.</summary>
    [Fact]
    public async Task Es_zamanli_iki_odemeden_biri_kaydedilir()
    {
        var c = await platform.RegisterCompanyAsync("Yarış A.Ş.");
        var s = await c.CreateScenarioAsync();
        await Onayla(c, s.Payment);
        var url = $"/api/hakedisler/{s.Payment}/odeme";
        await c.PutAsync($"{url}/belgeler", TumBelgeler(Bugun));
        var sonuclar = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => c.Http.PostAsJsonAsync($"{url}/kayitlar", new { tarih = Bugun, tutar = 107_000 })));
        Assert.Single(sonuclar, r => r.IsSuccessStatusCode);
        Assert.Equal(107_000, D((await c.GetAsync(url)).GetProperty("ozet"), "odenen"));
    }
}
