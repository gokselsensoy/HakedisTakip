# Örnek ihale

Hayali bir kreş inşaatının ihale dosyası. Kurum, iş, miktar ve fiyatlar uydurmadır; hiçbir gerçek ihaleden metin alınmamıştır. Kendi üretimimizdir; [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/deed.tr) ile kullanılabilir (kaynak: HakedisTakip, github.com/gokselsensoy/HakedisTakip).

| Dosya | İçerik |
|---|---|
| `teklif-cetveli.pdf` | 12 kalemlik birim fiyat teklif cetveli |
| `ihale-dokumani.pdf` | İdari şartname, sözleşme tasarısı ve birim fiyat tarifleri |
| `teklif-hatali.xlsx` | Hatalı fiyatlı teklif |
| `teklif-dogru.xlsx` | Aynı teklifin hatasız hali |
| `konut-cetveli.csv` | [Örnek konut modelinin](../ifc/README.md) Rev B miktarlarına göre yazılmış 4 kalemlik cetvel; model karşılaştırması içindir. Bilerek kalıp eksik, demir fazla yazıldı, tuğla duvar konmadı |

Bilerek konan hatalar (`Tender.UnitTests` hepsinin bulunduğunu ve başka bulgu çıkmadığını denetler):

- Cetvelde 6. sıra atlanmış (C4).
- `15.250.1111` pozunun tarifi yok (T1); `15.341.1003` pozunun tarifi var ama cetvelde yok (T2).
- `15.185.1005` cetvelde m², tarifte ve birim fiyat listesinde m³ (T3, K1).
- Fiyat farkı şartnamede yok, sözleşmede var (M1). Benzer iş tanımı boş (M2).
- Hatalı teklifte: 3. sırada tutar 9.000 TL fazla (F1), 8. sırada miktar 1.480 yerine 1.840 (F4), 10. sırada fiyat yok (F3), toplam yanlış (F2).

Yeniden üretme (tarih bilgisi yüzünden dosya özeti değişir, içerik değişmez):

```bash
dotnet run --project tools/TenderEval -- uret datasets/ihale
```
