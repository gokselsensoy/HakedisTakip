# Alan sözlüğü (Türkçe ↔ kod)

Karar: [ADR-004](adr/004-kod-dili-ve-sozluk.md). Yeni terim eklendikçe güncellenir.

| Türkçe | Kodda | Not |
|---|---|---|
| Hakediş | `ProgressPayment` | Uluslararası literatürde "valuation" / "progress claim" |
| Ara / kesin hakediş | `Interim` / `Final` | |
| Geçici / kesin kabul | `ProvisionalAcceptance` / `FinalAcceptance` | Hakediş kodunda bugün `GeciciKabul`, `KesinKabul` |
| Teminat iadesi | `RetentionRelease` | Hakediş kodunda bugün `TeminatIadesi` |
| Vade | `DueDate` | Hakediş kodunda bugün `OdemeVadesi` |
| Poz | `PozCode` | Türkçe terim korunur; ÇŞB poz numarası (ör. 15.150.1005) |
| Metraj | `Takeoff`, `QuantitySheet` | |
| Birim fiyat teklif cetveli | `UnitPriceSchedule` | KİK015.5/Y |
| Teminat kesintisi | `Retention` | |
| KDV tevkifatı | `VatWithholding` | |
| Yeşil defter | `MeasurementBook` | |
| Fiyat farkı | `PriceAdjustment` | Hakediş kodunda bugün `FiyatFarki` |
| İş artışı / eksilişi | `ChangeOrder` | Hakediş kodunda bugün `IsDegisikligi` |
| Ölçü kuralları | `MeasurementRules` | Boşluk düşme, kalıp teması, donatı oranı |
| Poz eşleme kuralı | `MappingRule` | |
| Model revizyonu | `ModelRevision` | |
| Kalıp alanı | `FormworkArea` | |
| Donatı ağırlığı | `RebarWeight` | |
| Metraj hazırlığı | `ReadinessReport` | IDS kurallarıyla ölçülür |
| İhale | `TenderFile` | Modül adı `Tender` |
| Cetvel kalemi | `BidItem` | |
| Birim fiyat tarifi | `Tariff` | Fiyata neyin dahil olduğu |
| Fiyat dışı unsur aralığı | `NonPriceBand` | Kalemin teklif içindeki payı |
| Bulgu | `Finding` | Kodları: `docs/ihale-kontrolleri.md` |

