using BuildingBlocks.Application.Security;
using ClosedXML.Excel;
using Npgsql;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace IntegrationTests;

/// <summary>Faz 3: aşamalı onay, denetim zinciri, fiyat farkı, iş değişikliği, metraj, ek dosya ve dosyadan kalem alma.</summary>
[Collection(PlatformCollection.Name)]
public class HakedisSureciTests(PlatformFixture platform)
{
    private static decimal D(JsonElement e, string name) => e.GetProperty(name).GetDecimal();
    private static string S(JsonElement e, string name) => e.GetProperty(name).ToString();

    private static async Task Hata(HttpStatusCode status, string kod, Task<HttpResponseMessage> istek)
    {
        var yanit = await istek;
        var govde = await yanit.Content.ReadAsStringAsync();
        Assert.True(status == yanit.StatusCode, $"{yanit.StatusCode}: {govde}");
        Assert.Contains(kod, govde);
    }

    /// <summary>100 m³ × 1.000 ₺ beton + 50 ton × 20.000 ₺ demir; henüz taslak sözleşme.</summary>
    private static async Task<Guid> TaslakSozlesme(ApiClient c)
    {
        var no = Guid.NewGuid().ToString("N")[..8];
        var proje = await c.CreateAsync("/api/projects", new { code = $"P-{no}", name = "Proje" });
        var taseron = await c.CreateAsync("/api/taseronlar", new { unvan = "Taşeron", vergiNo = Random.Shared.NextInt64(1_000_000_000, 9_999_999_999).ToString() });
        var id = await c.CreateAsync("/api/sozlesmeler", ApiClient.ContractBody(proje, taseron, $"S-{no}"));
        await c.CreateAsync($"/api/sozlesmeler/{id}/kalemler", new { pozNo = "15.150.1006", tanim = "Beton", birim = "m³", miktar = 100, birimFiyat = 1000 });
        await c.CreateAsync($"/api/sozlesmeler/{id}/kalemler", new { pozNo = "15.160.1003", tanim = "Demir", birim = "ton", miktar = 50, birimFiyat = 20000 });
        return id;
    }

    private static async Task<(Guid Id, Guid Beton)> YeniHakedis(ApiClient c, Guid sozlesme, string bas, string bit, decimal? beton = null)
    {
        var id = await c.CreateAsync("/api/hakedisler", new { sozlesmeId = sozlesme, donemBaslangic = bas, donemBitis = bit });
        var kalem = (await c.GetAsync($"/api/hakedisler/{id}")).GetProperty("kalemler")[0].GetProperty("id").GetGuid();
        if (beton is { } m) await c.PutAsync($"/api/hakedisler/{id}/miktarlar", new { kalemler = new[] { new { hakedisKalemiId = kalem, kumulatifMiktar = m } } });
        return (id, kalem);
    }

    [Fact]
    public async Task Dort_asamali_onay_farkli_kullanicilarla_ve_gerekceli_redle()
    {
        var admin = await platform.RegisterCompanyAsync("Onay A.Ş.");
        var sozlesme = await TaslakSozlesme(admin);
        await admin.PutAsync($"/api/sozlesmeler/{sozlesme}/onay-asamalari", new[] { "Finans", "Saha", "TeknikOfis", "ProjeMuduru" });
        await admin.PostAsync($"/api/sozlesmeler/{sozlesme}/aktiflestir");
        var (h, _) = await YeniHakedis(admin, sozlesme, "2026-01-01", "2026-01-31", 10);
        var url = $"/api/hakedisler/{h}";
        await admin.PostAsync($"{url}/onaya-gonder");

        var saha = await platform.InviteAsync(admin, Roles.Site);
        var teknik = await platform.InviteAsync(admin, Roles.TechnicalOffice);
        var mudur = await platform.InviteAsync(admin, Roles.ProjectManager);
        var finans = await platform.InviteAsync(admin, Roles.Finance);

        await Hata(HttpStatusCode.Forbidden, "ONAY_YETKISI_YOK", finans.Http.PostAsync($"{url}/onayla", null));
        await saha.PostAsync($"{url}/onayla");
        await Hata(HttpStatusCode.BadRequest, "VALIDATION_ERROR", teknik.Http.PostAsJsonAsync($"{url}/reddet", new { redNotu = "" }));
        await teknik.PostAsync($"{url}/reddet", new { redNotu = "Ataşman eksik" });
        Assert.Equal("Taslak", S(await admin.GetAsync(url), "durum"));

        await admin.PostAsync($"{url}/onaya-gonder");
        foreach (var kisi in new[] { saha, teknik, mudur }) await kisi.PostAsync($"{url}/onayla");
        Assert.Equal("Finans", S(await admin.GetAsync(url), "bekleyenAsama"));
        await finans.PostAsync($"{url}/onayla");

        var son = await admin.GetAsync(url);
        Assert.Equal("Onaylandi", S(son, "durum"));
        var kayitlar = son.GetProperty("onayKayitlari").EnumerateArray().Select(k => $"{S(k, "islem")}:{S(k, "asama")}").ToArray();
        Assert.Equal(["OnayaGonderildi:", "Onaylandi:Saha", "Reddedildi:TeknikOfis", "OnayaGonderildi:",
            "Onaylandi:Saha", "Onaylandi:TeknikOfis", "Onaylandi:ProjeMuduru", "Onaylandi:Finans"], kayitlar);
    }

    [Fact]
    public async Task Denetim_kaydi_degistirilemez_ve_zincir_bozulmayi_yakalar()
    {
        var c = await platform.RegisterCompanyAsync("Denetim A.Ş.");
        var s = await c.CreateScenarioAsync();
        var kayitlar = await c.GetAsync($"/api/denetim?kayitId={s.Payment}");
        Assert.Equal(["GirKumulatifMiktarlar", "CreateHakedis"], kayitlar.GetProperty("items").EnumerateArray().Select(k => S(k, "islem")));
        var dogru = await c.GetAsync("/api/denetim/dogrula");
        Assert.True(dogru.GetProperty("gecerli").GetBoolean());

        // Başarısız komut iz bırakmaz: geri alınan işlemle birlikte kaydı da gider.
        await Hata(HttpStatusCode.BadRequest, "SOZLESME_MIKTARI_ASILDI", c.Http.PutAsJsonAsync($"/api/hakedisler/{s.Payment}/miktarlar",
            new { kalemler = new[] { new { hakedisKalemiId = s.PaymentItem, kumulatifMiktar = 101 } } }));
        Assert.Equal(S(dogru, "kayitSayisi"), S(await c.GetAsync("/api/denetim/dogrula"), "kayitSayisi"));

        const string tablo = "progress_payment.\"DenetimKayitlari\"";
        var tenant = await platform.ScalarAsync<Guid>($"SELECT \"TenantId\" FROM {tablo} WHERE \"KayitId\" = '{s.Payment}' LIMIT 1");
        foreach (var sql in new[]
                 {
                     $"UPDATE {tablo} SET \"KullaniciAdi\" = 'x' WHERE \"TenantId\" = '{tenant}'",
                     $"DELETE FROM {tablo} WHERE \"TenantId\" = '{tenant}'", $"TRUNCATE {tablo}"
                 })
            Assert.Contains("değiştirilemez", (await Assert.ThrowsAsync<PostgresException>(() => platform.ExecuteAsync(sql))).MessageText);

        // Trigger'ı kapatabilen bir veritabanı yöneticisi kaydı değiştirirse zincir bunu gösterir.
        await platform.ExecuteAsync($"""
            ALTER TABLE {tablo} DISABLE TRIGGER USER;
            UPDATE {tablo} SET "Veri" = replace("Veri", '100', '900') WHERE "TenantId" = '{tenant}' AND "Islem" = 'GirKumulatifMiktarlar';
            ALTER TABLE {tablo} ENABLE TRIGGER USER;
            """);
        var bozuk = await c.GetAsync("/api/denetim/dogrula");
        Assert.False(bozuk.GetProperty("gecerli").GetBoolean());
        Assert.Equal(JsonValueKind.Number, bozuk.GetProperty("ilkBozukSira").ValueKind);
    }

    [Fact]
    public async Task Fiyat_farki_endeks_yoksa_bekler_sonra_ayrica_hesaplanir()
    {
        var c = await platform.RegisterCompanyAsync("Fiyat Farkı A.Ş.");
        var sozlesme = await TaslakSozlesme(c);
        await Hata(HttpStatusCode.BadRequest, "FIYAT_FARKI_KATSAYI_TOPLAMI", c.Http.PutAsJsonAsync($"/api/sozlesmeler/{sozlesme}/fiyat-farki",
            new { temelAy = "2025-12-01", bKatsayisi = 0.90, bilesenler = new[] { new { grup = "Iscilik", endeksKodu = "TUFE", agirlik = 0.4 } } }));
        await c.PutAsync($"/api/sozlesmeler/{sozlesme}/fiyat-farki", new
        {
            temelAy = "2025-12-15", bKatsayisi = 0.90,
            bilesenler = new[] { new { grup = "Iscilik", endeksKodu = "tufe", agirlik = 0.4 }, new { grup = "DigerMalzeme", endeksKodu = "YIUFE", agirlik = 0.6 } }
        });
        await c.PutAsync($"/api/sozlesmeler/{sozlesme}/is-programi", new[] { new { ay = "2026-01-01", tutar = 50000 }, new { ay = "2026-02-01", tutar = 50000 } });
        await c.PostAsync($"/api/sozlesmeler/{sozlesme}/aktiflestir");
        // Yürürlükteki sözleşmenin katsayıları değiştirilemez.
        await Hata(HttpStatusCode.BadRequest, "SOZLESME_TASLAK_DEGIL", c.Http.DeleteAsync($"/api/sozlesmeler/{sozlesme}/fiyat-farki"));
        await c.PutAsync("/api/endeksler", new[] { new { kod = "TUFE", ay = "2025-12-01", deger = 1000 }, new { kod = "YIUFE", ay = "2025-12-01", deger = 2000 } });

        var (h1, _) = await YeniHakedis(c, sozlesme, "2026-01-01", "2026-01-31", 50);
        var ilk = await c.GetAsync($"/api/hakedisler/{h1}");
        Assert.True(ilk.GetProperty("fiyatFarkiBekliyor").GetBoolean());
        Assert.Equal(0, D(ilk.GetProperty("icmal"), "fiyatFarkiTutari"));
        await c.PostAsync($"/api/hakedisler/{h1}/onaya-gonder");
        await c.PostAsync($"/api/hakedisler/{h1}/onayla");

        // Ocak: Pn = 0,4×1,05 + 0,6×1,02 = 1,032; Şubat: 0,4×1,10 + 0,6×1,05 = 1,07
        var csv = "Endeks Kodu;Ay;Değer\nTUFE;2026-01;1.050\nYIUFE;01.2026;2.040\nTUFE;2026-02;1.100\nYIUFE;2026-02;2.100\n";
        (await c.UploadAsync("/api/endeksler/dosya", "e.csv", Encoding.UTF8.GetBytes(csv))).EnsureSuccessStatusCode();

        var (h2, _) = await YeniHakedis(c, sozlesme, "2026-02-01", "2026-02-28", 80);
        var ikinci = await c.GetAsync($"/api/hakedisler/{h2}");
        var satirlar = ikinci.GetProperty("fiyatFarklari").EnumerateArray().Select(f => (S(f, "tur"), D(f, "pn"), D(f, "tutar"))).ToArray();
        Assert.Equal([("SonradanHesaplanan", 1.032m, 1440m), ("Kesin", 1.07m, 1890m)], satirlar); // 50.000×0,9×0,032 ve 30.000×0,9×0,07
        Assert.Equal(3330, D(ikinci.GetProperty("icmal"), "fiyatFarkiTutari"));

        // Onaylı hakedişin kopyası, endeks sonradan değişse de aynı kalır.
        await c.PostAsync($"/api/hakedisler/{h2}/onaya-gonder");
        await c.PostAsync($"/api/hakedisler/{h2}/onayla");
        await c.PutAsync("/api/endeksler", new[] { new { kod = "TUFE", ay = "2026-02-01", deger = 5000 } });
        Assert.Equal(3330, D((await c.GetAsync($"/api/hakedisler/{h2}")).GetProperty("icmal"), "fiyatFarkiTutari"));
        // Geriye dönük fark ikinci kez ödenmez.
        var (h3, _) = await YeniHakedis(c, sozlesme, "2026-03-01", "2026-03-31");
        Assert.Empty((await c.GetAsync($"/api/hakedisler/{h3}")).GetProperty("fiyatFarklari").EnumerateArray());
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString((await c.Http.GetByteArrayAsync($"/api/hakedisler/{h2}/rapor?format=Pdf"))[..4]));
        using var excel = new XLWorkbook(new MemoryStream(await c.Http.GetByteArrayAsync($"/api/hakedisler/{h2}/rapor?format=Excel")));
        Assert.Equal(["İcmal", "Yapılan İşler", "Fiyat Farkı", "Onay Geçmişi"], excel.Worksheets.Select(w => w.Name));
        Assert.Equal(3330, excel.Worksheet("Fiyat Farkı").LastRowUsed()!.Cell(8).GetValue<decimal>());
    }

    [Fact]
    public async Task Is_artisi_onaylaninca_taslak_hakedis_yeni_miktari_ve_pozu_gorur()
    {
        var admin = await platform.RegisterCompanyAsync("İş Artışı A.Ş.");
        var sozlesme = await TaslakSozlesme(admin);
        await admin.PostAsync($"/api/sozlesmeler/{sozlesme}/aktiflestir");
        var (h, beton) = await YeniHakedis(admin, sozlesme, "2026-01-01", "2026-01-31", 100);

        var id = await admin.CreateAsync($"/api/sozlesmeler/{sozlesme}/is-degisiklikleri", new
        {
            tarih = "2026-01-15", gerekce = "Temel derinliği arttı",
            satirlar = new object[] { new { pozNo = "15.150.1006", miktarFarki = 20 }, new { pozNo = "OZEL-01", tanim = "Yalıtım", birim = "m²", miktarFarki = 10 } }
        });
        var teknik = await platform.InviteAsync(admin, Roles.TechnicalOffice);
        Assert.Equal(HttpStatusCode.Forbidden, (await teknik.Http.PostAsync($"/api/is-degisiklikleri/{id}/onayla", null)).StatusCode);
        await Hata(HttpStatusCode.BadRequest, "YENI_POZ_FIYATI_YOK", admin.Http.PostAsync($"/api/is-degisiklikleri/{id}/onayla", null));
        await teknik.PutAsync($"/api/is-degisiklikleri/{id}/satirlar", new object[]
        {
            // İstemcinin gönderdiği sözleşme fiyatı dikkate alınmaz.
            new { pozNo = "15.150.1006", miktarFarki = 20, birimFiyat = 5 }, new { pozNo = "OZEL-01", tanim = "Yalıtım", birim = "m²", miktarFarki = 10, birimFiyat = 300 }
        });
        await admin.PostAsync($"/api/is-degisiklikleri/{id}/onayla");

        var s = await admin.GetAsync($"/api/sozlesmeler/{sozlesme}");
        Assert.Equal((1_123_000m, 1_100_000m), (D(s, "sozlesmeBedeli"), D(s, "ilkSozlesmeBedeli")));
        var hakedis = await admin.GetAsync($"/api/hakedisler/{h}");
        Assert.Equal(3, hakedis.GetProperty("kalemler").GetArrayLength());
        await admin.PutAsync($"/api/hakedisler/{h}/miktarlar", new { kalemler = new[] { new { hakedisKalemiId = beton, kumulatifMiktar = 120 } } });
        var liste = await admin.GetAsync($"/api/sozlesmeler/{sozlesme}/is-degisiklikleri");
        Assert.Equal(("Onaylandi", 23_000m), (S(liste[0], "durum"), D(liste[0], "netTutar")));
    }

    [Fact]
    public async Task Metraj_ve_ek_dosya_baska_firmaya_kapali()
    {
        var c = await platform.RegisterCompanyAsync("Metraj A.Ş.");
        var baska = await platform.RegisterCompanyAsync("Başka A.Ş.");
        var s = await c.CreateScenarioAsync();
        var url = $"/api/hakedisler/{s.Payment}";

        var csv = Encoding.UTF8.GetBytes("Açıklama;Adet;En;Boy;Yükseklik;Minha\nS1 kolonları;12;0,40;0,60;3;\nKapı boşluğu;1;0,5;0,5;0,4;evet\n");
        var okunan = await (await c.UploadAsync($"{url}/metraj-dosyasi", "metraj.csv", csv)).Content.ReadFromJsonAsync<JsonElement>();
        await c.PutAsync($"{url}/kalemler/{s.PaymentItem}/metraj", okunan);
        await c.PutAsync($"{url}/kalemler/{s.PaymentItem}/metraj", okunan); // yeniden kaydetmek satırları çoğaltmaz
        var h = await c.GetAsync(url);
        Assert.Equal(8.54m, D(h.GetProperty("kalemler")[0], "kumulatifMiktar"));
        Assert.Equal(2, h.GetProperty("metrajSatirlari").GetArrayLength());
        Assert.Equal("Excel", S(h.GetProperty("metrajSatirlari")[0], "kaynak"));

        var icerik = RandomNumberGenerator.GetBytes(5000);
        await Hata(HttpStatusCode.BadRequest, "VALIDATION_ERROR", c.UploadAsync($"{url}/dosyalar", "x.html", icerik, ("tur", "Atasman")));
        var yanit = await c.UploadAsync($"{url}/dosyalar", "ataşman.pdf", icerik, ("tur", "Atasman"), ("kalemId", s.PaymentItem.ToString()));
        yanit.EnsureSuccessStatusCode();
        var dosya = (await c.GetAsync(url)).GetProperty("ekDosyalar")[0];
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(icerik)), S(dosya, "sha256"));
        var dosyaUrl = $"{url}/dosyalar/{S(dosya, "id")}";
        var inen = await c.Http.GetAsync(dosyaUrl);
        Assert.Equal(icerik, await inen.Content.ReadAsByteArrayAsync());
        Assert.Equal("attachment", inen.Content.Headers.ContentDisposition!.DispositionType);

        Assert.Equal(HttpStatusCode.NotFound, (await baska.Http.GetAsync(dosyaUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await baska.Http.DeleteAsync(dosyaUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await baska.UploadAsync($"{url}/dosyalar", "a.pdf", icerik, ("tur", "Atasman"))).StatusCode);
        Assert.Equal(0, (await baska.GetAsync($"/api/denetim?kayitId={s.Payment}")).GetProperty("totalCount").GetInt32());

        await c.PostAsync($"{url}/onaya-gonder");
        await Hata(HttpStatusCode.BadRequest, "HAKEDIS_DUZENLENEMEZ", c.Http.DeleteAsync(dosyaUrl)); // onaya giden hakedişin kanıtı silinemez
    }

    [Fact]
    public async Task Modelden_alinan_metraj_sonraki_hakedise_onceki_olarak_gecer()
    {
        var c = await platform.RegisterCompanyAsync("Model Metraj A.Ş.");
        var s = await c.CreateScenarioAsync();
        object Satir(string kaynak, string? kaynakRef, decimal boy) =>
            new { aciklama = "Kolon", adet = 1, en = (decimal?)null, boy, yukseklik = (decimal?)null, minha = false, kaynak, kaynakRef };
        await c.PutAsync($"/api/hakedisler/{s.Payment}/kalemler/{s.PaymentItem}/metraj",
            new[] { Satir("Ifc", "3OJ0fhoaDTqRS_F5HMtmcS", 2.5m), Satir("Elle", null, 1m) });
        await c.PostAsync($"/api/hakedisler/{s.Payment}/onaya-gonder");
        await c.PostAsync($"/api/hakedisler/{s.Payment}/onayla");
        Assert.Empty((await c.GetAsync($"/api/hakedisler/{s.Payment}")).GetProperty("oncekiModelMetraji").EnumerateArray());

        var ikinci = await c.CreateAsync("/api/hakedisler", new { sozlesmeId = s.Contract, donemBaslangic = "2026-02-01", donemBitis = "2026-02-28" });
        var onceki = (await c.GetAsync($"/api/hakedisler/{ikinci}")).GetProperty("oncekiModelMetraji").EnumerateArray().Single();
        Assert.Equal(("15.150.1006", "3OJ0fhoaDTqRS_F5HMtmcS", 2.5m), (S(onceki, "pozNo"), S(onceki, "globalId"), D(onceki, "miktar")));
    }

    [Fact]
    public async Task Birim_fiyat_cetveli_dosyadan_onizlenip_eklenir()
    {
        var c = await platform.RegisterCompanyAsync("Dosya A.Ş.");
        var sozlesme = await TaslakSozlesme(c);
        var csv = "Örnek İnşaat A.Ş. teklif cetveli;;;;\nSıra;Poz No;İmalatın Adı;Birimi;Miktarı;Teklif Fiyatım\n1;OZEL-1;Duvar;m2;1.250,5;450,75\n2;OZEL-2;Sıva;m2;abc;100\n";
        var url = $"/api/sozlesmeler/{sozlesme}/kalem-dosyasi";
        var ilk = await (await c.UploadAsync(url, "cetvel.csv", Encoding.UTF8.GetBytes(csv))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, ilk.GetProperty("eslesme").GetProperty("birimFiyat").ValueKind);

        var on = await (await c.UploadAsync(url, "cetvel.csv", Encoding.UTF8.GetBytes(csv), ("birimFiyat", "Teklif Fiyatım"))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, on.GetProperty("hataliSatirSayisi").GetInt32());
        var gecerli = on.GetProperty("satirlar").EnumerateArray().Where(s => s.GetProperty("hata").ValueKind == JsonValueKind.Null).ToArray();
        Assert.Equal(2, (await c.GetAsync($"/api/sozlesmeler/{sozlesme}")).GetProperty("kalemler").GetArrayLength()); // önizleme kaydetmez

        await c.PostAsync($"/api/sozlesmeler/{sozlesme}/kalemler/toplu", gecerli);
        var eklenen = (await c.GetAsync($"/api/sozlesmeler/{sozlesme}")).GetProperty("kalemler").EnumerateArray().Single(k => S(k, "pozNo") == "OZEL-1");
        Assert.Equal((1250.5m, 450.75m), (D(eklenen, "miktar"), D(eklenen, "birimFiyat")));
    }
}
