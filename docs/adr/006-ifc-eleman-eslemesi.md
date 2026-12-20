# ADR-006 — Revizyonlar arası eleman eşlemesi: GlobalId + yedek eşleme

Tarih: 20.12.2026 · Durum: Kabul · Dayanak: `docs/discovery/04-spike-c-ifc-goruntuleyici.md`

## Bağlam

Revizyon farkı (eklenen / silinen / değişen eleman, Δ miktar × birim fiyat) iki IFC dosyasındaki aynı elemanı eşlemeye dayanıyor. Revit GlobalId'yi genelde kararlı üretiyor; ArchiCAD'de "Keep ARCHICAD IFC ID" kapalıysa her dışa aktarımda GlobalId'ler değişiyor. Spike C'de sunucudaki GlobalId ile tarayıcıdaki eleman 9/9 eşlendi.

## Karar

- Birincil eşleme anahtarı **IFC GlobalId**. Sunucu, veritabanı ve görüntüleyici arasındaki ortak kimlik budur; expressID / localId yalnız istemci içinde kullanılır.
- GlobalId eşleşmesi düşükse (ör. ortak GlobalId oranı < %50) **yedek eşleme** devreye girer: aynı IFC sınıfı + aynı kat + sınır kutusu örtüşmesi (IoU) + ad/tip benzerliği. Yedek eşlemeyle bulunan çiftler arayüzde "tahmini eşleşme" olarak işaretlenir ve kullanıcı onayına sunulur.
- Doğrulama: aynı model çiftinde sonuçlar IfcOpenShell `ifcdiff` çıktısıyla CI'da karşılaştırılır.
- Silinen elemanlar fark ekranında eski revizyondan yarı saydam olarak gösterilir.

## Sonuçlar

- Kullanıcıya dışa aktarma ayarları için uyarı gösterilir (ArchiCAD kimlik ayarı, Revit'te "IFC GUID'i parametreye yaz").
- Yedek eşlemenin doğruluğu kendi ürettiğimiz Rev A / Rev B modelleriyle ölçülür (Faz 4).
