# Spike A — xBIM geometri motoru Linux'ta çalışıyor mu?

Tarih: 20.12.2026 · Kod: `spikes/A-xbim-linux/`

## Soru

IFC metraj modülünde geometri (hacim, alan, kalıp yüzeyi) hesabı .NET içinde xBIM ile mi yapılmalı, yoksa Python/IfcOpenShell sidecar mı gerekir? Yayın ortamı Linux (Docker).

## Yöntem

Bellekte 5,00 × 0,20 m kesitli, 3,00 m yüksekliğinde ekstrüde bir `IfcWall` (IFC4) oluşturulup dosyaya yazıldı; aynı dosyanın hacmi üç ortamda hesaplandı. Beklenen hacim: **3,0000 m³**.

| Ortam | Kütüphane | Sonuç | Süre |
|---|---|---|---|
| Windows 11 x64 | Xbim.Essentials 6.1.605 + Xbim.Geometry 6.3.891-netcore | ✅ 3,0000 m³ | 325 ms (ilk çağrı, motor yükleme dahil) |
| Linux (Ubuntu 24.04, `mcr.microsoft.com/dotnet/sdk:10.0`) | aynı paketler | ❌ `Unable to locate v6 Geometry Engine in win-x64` | — |
| Linux (`python:3.12-slim`) | IfcOpenShell 0.9.0.post1 | ✅ 3,0000 m³ | 12 ms |

## Bulgular

- **xBIM'in dosya katmanı (Xbim.Essentials) Linux'ta çalışıyor:** IFC oluşturma, yazma ve okuma sorunsuz.
- **xBIM geometri motoru Linux'ta çalışmıyor.** NuGet paketi yalnızca `win-x64` ve `win-x86` yerel ikilileri içeriyor (`Ijwhost.dll` → C++/CLI karma derleme), `Xbim.Geometry.Occt 7.8.1` de yalnızca Windows yerel klasörleri taşıyor. Bu bir yapılandırma eksiği değil, paketin mimari sınırı.
- **IfcOpenShell Linux'ta çalışıyor**, `pip install ifcopenshell` ile tek adımda kuruluyor ve aynı sonucu veriyor.

## Karar → ADR-003

- .NET tarafı: Xbim.Essentials yalnızca **okuma/yazma ve Qto (IfcElementQuantity) değerleri** için kullanılır.
- Geometri tabanlı hesaplar (hacim doğrulaması, kalıp yüzeyi, boşluk düşümü) ve `ifcdiff` / `ifctester` (IDS) için **Python sidecar (`aec-worker`, IfcOpenShell)** kurulur.
- İş kuralları (poz eşleme, metraj kuralları, Δ × birim fiyat) .NET'te kalır; sidecar durumsuz bir hesap servisidir.
