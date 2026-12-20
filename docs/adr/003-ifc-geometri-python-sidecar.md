# ADR-003 — IFC geometrisi için Python/IfcOpenShell yardımcı servisi

Tarih: 20.12.2026 · Durum: Kabul · Dayanak: `docs/discovery/02-spike-a-xbim-linux.md`

## Bağlam

IFC metraj modülü hacim, alan ve kalıp yüzeyi için geometri motoruna ihtiyaç duyuyor. Yayın ortamı Linux (Docker). Spike A ölçümü:

| | Windows | Linux |
|---|---|---|
| Xbim.Essentials (okuma/yazma) | ✅ | ✅ |
| Xbim.Geometry 6.3.891-netcore | ✅ 3,0000 m³ | ❌ yalnız `win-x64/x86` yerel ikilileri var |
| IfcOpenShell 0.9.0 | — | ✅ 3,0000 m³, 12 ms |

## Karar

- .NET tarafında **Xbim.Essentials**: IFC okuma, mekânsal yapı, özellik setleri ve Qto (IfcElementQuantity) değerleri.
- Geometri hesapları, `ifcdiff` ve `ifctester` (IDS) için **`aec-worker`**: Python + IfcOpenShell, FastAPI ile durumsuz bir HTTP servisi, Docker Compose'da ayrı konteyner.
- İş kuralları (poz eşleme, Türk metraj kuralları, Δ miktar × birim fiyat) **.NET'te** kalır; yardımcı servis yalnız "bu elemanın hacmi/yüzeyi nedir" sorusunu yanıtlar.
- Uzun işler Hangfire işi olarak kuyruğa alınır; ilerleme SignalR ile arayüze bildirilir.

## Sonuçlar

- İki dilli bir sistem: Python servisi için ayrı test ve sözleşme (OpenAPI) gerekir.
- IfcOpenShell LGPL; ayrı süreç olarak kullanıldığı için platform kodunun lisansını etkilemez.
- xBIM Linux geometri desteği gelirse bu karar yeniden değerlendirilir.
