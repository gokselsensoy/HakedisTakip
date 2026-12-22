# ADR-004 — Kod İngilizce, arayüz Türkçe, alan sözlüğü

Tarih: 20.12.2026 · Durum: Kabul

## Bağlam

Mevcut HakedisTakip kodu Türkçe adlandırma kullanıyor (`Hakedis`, `KumulatifMiktarGir`). Portföy Türkiye'nin yanında Avrupa'daki AEC yazılım şirketlerine de gösterilecek; kod inceleyen kişi Türkçe bilmeyebilir. Öte yandan hakediş, poz, metraj gibi terimlerin birebir İngilizce karşılığı yok.

## Karar

- Yeni modüllerde kod (sınıf, metot, tablo adları) **İngilizce**. Mevcut hakediş kodu İngilizceye ayrı bir adımda çevrilir (Faz 2 taşımasından bilerek ayrıldı, ADR-008).
- Kullanıcı arayüzü ve kullanıcıya dönen hata mesajları **Türkçe**; İngilizce ikinci dil (react-i18next, kaynak dosyaları).
- Karşılığı olmayan veya karıştırılabilecek terimler için `docs/sozluk.md` tutulur. Örnek eşleme:

| Türkçe | Kodda | Not |
|---|---|---|
| Hakediş | `ProgressPayment` | Uluslararası literatürde "valuation" / "progress claim" |
| Ara / kesin hakediş | `Interim` / `Final` | |
| Poz | `PozCode` | Türkçe terim korunur; ÇŞB poz numarası (ör. 15.150.1005) |
| Metraj | `Takeoff`, `QuantitySheet` | |
| Birim fiyat teklif cetveli | `UnitPriceSchedule` | KİK015.5/Y |
| Teminat kesintisi | `Retention` | |
| KDV tevkifatı | `VatWithholding` | |
| Yeşil defter | `MeasurementBook` | |
| Fiyat farkı | `PriceAdjustment` | |

## Sonuçlar

- Alan uzmanlığı Türkçe terimlerle README ve sözlükte görünür kalır; kod uluslararası okunabilir olur.
- Mevzuata atıf yapan yorumlar Türkçe kalabilir (madde adları çevrilmez).
