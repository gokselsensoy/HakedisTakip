# ADR-012 — Revit eklentisi: ince istemci, hesap sunucuda

Tarih: 23.12.2026 · Durum: Kabul · Dayanak: ADR-006, ADR-009

## Bağlam

Cetvel–model farkını görmek için IFC dışa aktarıp yüklemek gerekiyor. Tasarımcı farkı Revit'in içinde görmek ister. Eklenti Revit'in sürecinde çalışır: Revit 2025 ve 2026 .NET 8, Revit 2027 .NET 10 kullanır. CI'da Revit yoktur.

## Karar

- **Metraj kuralları eklentiye kopyalanmaz.** Eklenti elemanları gönderir, sunucu IFC ile aynı hesaplayıcıyı kullanır. Aynı model iki yerde farklı sonuç vermez, kural değişince eklenti dağıtılmaz.
- **Karşılaştırma sorgudur.** Gönderilen elemanlar saklanmaz; model veya revizyon oluşmaz. Onay ve hakediş yalnız yüklenen IFC'den yapılır.
- **Revit'e bağlı kod ince tutulur.** Birim çevrimi, sınıf ve kimlik eşlemesi, istemci ve seçim mantığı `Addins.Revit.Core` içindedir; Revit API'sine referans vermez, CI'da denenir.
- **Çekirdek sunucu projelerine referans vermez** (.NET 8 ister). JSON tipleri tekrarlanır; uyumu, istemciyi gerçek API'ye bağlayan entegrasyon testi korur.
- **Kimlik, IFC ile aynıdır.** GlobalId, Revit'in dışa aktarma Guid'inden üretilir; tip adı "Aile:Tip" yazılır. Böylece web'de öğretilen tip eşlemesi eklentide de geçerlidir.
- **Parola saklanmaz,** oturum çerezi bellekte durur. `https` zorunludur; `http` yalnız aynı bilgisayar için kabul edilir.

## Sonuçlar

- Geometri olmadığı için kalıp alanı çıkmaz. Miktarı alınamayan poz artık "modelde yok" değil "karşılaştırılamadı" görünür; bu düzeltme geometrisi hesaplanmamış IFC revizyonlarında da geçerlidir.
- Revit'te doğrulanmamış varsayımlar: `ExportUtils.GetExportId` ile IFC GlobalId'sinin aynı olması, alan parametrelerinin duvarda tek yüz ve döşemede plan alanı vermesi. İlk Revit denemesinde bakılacak.
