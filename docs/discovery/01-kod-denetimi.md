# Faz 0 — Kod denetimi

Tarih: 20.12.2026 · Kapsam: `main` dalı (commit `4d9a4cb`)

## Mevcut yapı

| Katman | İçerik |
|---|---|
| Domain | `Proje`, `Taseron`, `Sozlesme` (+`SozlesmeKalemi`), `Hakedis` (+`HakedisKalemi`, `HakedisKesintisi`); değer nesnesi `KesintiOranlari`; `ParaHesabi.Yuvarla` |
| Application | CQRS (MediatR) — her özellik `Features/<Alan>/Commands|Queries` altında; FluentValidation pipeline |
| Infrastructure | EF Core + PostgreSQL, tek `ApplicationDbContext`, tek şema; rapor üreticileri (ClosedXML, QuestPDF) |
| WebApi | 4 controller, SignalR hub, Hangfire (kurulu, iş yok), geliştirme kimlik doğrulaması |
| Integration / Observability | Şablondan kalan iskelet; hakediş tarafından kullanılmıyor |
| Testler | `tests/Domain.Tests` — 17 test, tamamı domain |

## Hesap motoru nerede?

Tamamı `Domain/Entities/Hakedisler/Hakedis.cs` içindeki hesaplanan özelliklerde:

```
BuDonemIsTutari  = Σ kalem.BuDonemTutari
KdvTutari        = yuvarla(BuDonemIsTutari × KdvOrani)
KdvTevkifatTutari= yuvarla(KdvTutari × KdvTevkifatOrani)          ← her zaman uygulanıyor
TeminatKesintisi = yuvarla(BuDonemIsTutari × TeminatOrani)          ← tek model (özel sektör retention)
Diğer kesintiler = elle girilen tutarlar (avans, ceza, malzeme…)    ← hesaplanmıyor
Net              = C + D − E − F − G
```

Oranlar `KesintiOranlari` ile sözleşmeden hakedişe kopyalanıyor (iyi: sonradan değişen oran geçmişi bozmaz).

## Bulgular

| # | Bulgu | Etki | Faz |
|---|---|---|---|
| 1 | Hesap kuralları entity içinde sabit kodlu; kural seti (özel / kamu) kavramı yok | 7 mevzuat düzeltmesi bu yapıya sığmaz → hesap motoru ayrı bir domain servisine (`HakedisHesaplayici`) ve sözleşme düzeyinde `HesapProfili`ne taşınmalı | 1 |
| 2 | Tevkifat; alıcı tipi, 5 M TL eşiği, tevkifat kodu bilmiyor | Yanlış KDV tevkifatı | 1 |
| 3 | Stopaj, damga vergisi, SGK/vergi borcu mahsubu satırları yok | İcmal eksik | 1 |
| 4 | Avans mahsubu ve gecikme cezası serbest tutar | Kamu kuralı (×1,5; günlük oran × gün × ilk bedel) uygulanamıyor | 1 |
| 5 | Teminat tek yüzde; kümülatif teminat ve iade takibi yok | Kamu modeli (%3 + fiyat farkının %6'sı) yok | 1 / 6 |
| 6 | `TenantId` yok, tek DbContext ve tek şema | Modüler monolit ve çok firmalı yapı için taşıma gerekiyor | 2 |
| 7 | Gerçek kimlik doğrulama yok (yalnız Development handler); `CreatedBy` alanları var ama rol/yetki yok | Roller ve onay zinciri eklenemiyor | 2 / 3 |
| 8 | Onay tek adım (Taslak → Onayda → Onaylandı); kim onayladı kaydı tutulmuyor | Çok seviyeli onay + değiştirilemez denetim kaydı gerekiyor | 3 |
| 9 | Testler yalnız domain; Application, API ve rapor üreticisi testsiz; altın senaryo (elle hesaplanmış tam icmal) yok | Faz 1'in çıkış koşulu | 1 |
| 10 | `SozlesmeKalemi.PozNo` serbest metin; poz kütüphanesi yok | Metraj ve ihale modülleriyle ortak dil kurulamaz → Catalog modülü | 2 |
| 11 | Hangfire, SignalR, Integration projesi kurulu ama kullanılmıyor | Outbox işleyici (Hangfire) ve ilerleme bildirimi (SignalR) için hazır altyapı | 2 / 4 |

## Güçlü yanlar (korunacak)

- Kümülatif model ve "önceki = son onaylı hakediş" kuralı doğru.
- Kuruşa yuvarlama tek yerde; dönem toplamlarının kümülatife eşitliği testli.
- Onaylanan hakedişin kilitlenmesi ve gerekçeli red domain kuralı olarak korunuyor.
- Hakediş oluşturulurken oranların kopyalanması (snapshot).

## Faz 1 için sonuç

Hesap motoru `Hakedis` entity'sinden çıkarılıp test edilebilir bir saf fonksiyona (`HakedisHesaplayici.Hesapla(girdi) → Icmal`) dönüştürülecek. Kurallar sözleşmeye bağlı bir `HesapProfili` (Özel / Kamu + parametreler) ile seçilecek. Mevcut 17 test korunacak; altın senaryolar bunun üzerine yazılacak.
