# ADR-001 — Tek platform, modüler monolit

Tarih: 20.12.2026 · Durum: Kabul

## Bağlam

Üç ürün fikri (ihale denetçisi, IFC metraj, hakediş) aynı alan nesneleri üzerinde çalışıyor: proje, poz, birim, miktar, birim fiyat, sözleşme. Birlikte bir yapı projesinin ihale → tasarım → uygulama zincirini kapatıyorlar. Geliştirici tek kişi; hedef iş başvurularında gösterilecek, yayında çalışan bir portföy.

## Seçenekler

1. Üç ayrı repo / üç ayrı uygulama — basit, ama ortak poz/metraj modeli üç kez yazılır, hikâye kopuk kalır.
2. Mikroservisler — tek kişi için dağıtık sistem maliyeti (ağ, sürümleme, gözlem) faydasından büyük.
3. **Modüler monolit** — tek deploy, tek repo; modüller net sınırlarla ayrı.

## Karar

Seçenek 3. Modüller: `Catalog` (versiyonlu ÇŞB poz kütüphanesi), `Projects`, `Tender` (ihale denetçisi), `Takeoff` (IFC metraj), `ProgressPayment` (hakediş), `Identity`.

- Her modülün kendi PostgreSQL şeması ve DbContext'i vardır; başka modülün tablosuna doğrudan erişilmez.
- `SharedKernel` yalnız değer nesneleri içerir: `PozCode`, `Unit`, `Quantity`, `Money`, `TenantId`, `ProjectId`.
- Modüller arası iletişim: yalnız `Contracts` projesindeki arayüzler ve entegrasyon olayları (`TeklifKabulEdildi`, `MetrajRevizyonuOnaylandi`), outbox üzerinden (Hangfire işler).
- Hakediş miktarı başka bir modülden gelen olayla **onaysız değişmez**; olay yalnız taslak üretir.
- Sınırlar mimari testlerle (NetArchTest) CI'da korunur.
- Her modül feature flag ile tek başına açılabilir; portföyde üç ayrı vaka çalışması olarak anlatılır.

## Sonuçlar

- Mevcut HakedisTakip kodu Faz 2'de `ProgressPayment` modülüne taşınır.
- Bir modül ölçülmüş bir ihtiyaçla (ör. IFC işleme yükü) ayrı servise çıkarılabilir; ADR-003'teki yardımcı servis bunun ilk örneğidir.
- Risk: kapsam şişmesi. Önlem: her faz yayında bir sürümle kapanır, sonraki faz önceki bitmeden başlamaz.
