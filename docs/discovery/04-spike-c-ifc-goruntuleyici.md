# Spike C — React'te IFC görüntüleme ve GlobalId eşlemesi

Tarih: 20.12.2026 · Kod: `spikes/C-ifc-goruntuleyici/`

## Soru

Revizyon farkı ekranı için: (1) IFC dosyası React içinde açılabilir mi, (2) sunucudan gelen **GlobalId** listesiyle görüntüleyicideki eleman eşlenip renklendirilebilir mi, (3) eleman listesi (sınıf, ad, GlobalId) tarayıcıda okunabilir mi?

## Yöntem

- Örnek model `ornek/ornek_bina.py` ile IfcOpenShell'de üretildi: 6 × 4 m, tek katlı; 4 duvar, 1 döşeme, 4 kolon (IFC4). Kendi modelimiz olduğu için lisans sorunu yok; Faz 4'te "Rev A" test modeli olarak genişletilecek.
- React 19 + Vite; `@thatopen/components` 3.6.1, `@thatopen/fragments` 3.6.2, `web-ifc` 0.0.81, `three` 0.187.0.
- IFC → Fragments dönüşümü tarayıcıda (`IfcLoader`), ardından `getItemsOfCategories` → `getGuidsByLocalIds` ve ters yönde `getLocalIdsByGuids` → `highlight`.

## Sonuç

![Spike C ekran görüntüsü](spike-c-goruntuleyici.jpg)

| Kontrol | Sonuç |
|---|---|
| IFC'nin tarayıcıda açılması | ✅ 158 ms (9 eleman, 12 KB) |
| GlobalId'ler IfcOpenShell çıktısıyla aynı mı | ✅ 9/9 birebir |
| GlobalId → yerel id → renklendirme | ✅ D2 sarı ("değişti") |
| Ad (Name) ve sınıf okunması | ✅ |
| Konsol hatası | Yok |

## Bulgular ve notlar

- `web-ifc` wasm dosyaları ve fragments worker'ı uygulamanın `public/` klasöründen sunulmalı (`autoSetWasm: false`, `wasm.path`). Bunlar derleme sırasında `node_modules`'tan kopyalanacak, repoya konmayacak.
- Kamera otomatik kadrajlanmıyor; Faz 4'te model sınır kutusuna göre kadraj eklenecek.
- "Silindi" bir elemanı yeni revizyonda göstermek mümkün değil (yeni modelde yok): fark ekranında ya eski revizyon yarı saydam üst üste bindirilecek ya da silinenler yalnız listede gösterilecek. Faz 4 tasarım kararı.
- Büyük dosyalar (100 MB+) için IFC → Fragments dönüşümü sunucuda yapılıp `.frag` dosyası önbelleğe alınmalı; bu spike'ta ölçülmedi.

## Karar → ADR-003 ve ADR-006

- 3B görüntüleyici: `@thatopen/components` (MIT) + `web-ifc` (MPL-2.0).
- Sunucu ile görüntüleyici arasındaki ortak anahtar **IFC GlobalId**'dir; yerel id'ler (expressID / localId) yalnız istemci içinde kullanılır.
