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
- Eklenti projesi (`src/Addins/Revit/Plugin`) çözüme eklenmedi, çünkü derlenmesi için Revit kurulu olmalıdır. CI yalnız çekirdeği derler ve dener.
- İmzasız olduğu için Revit, eklenti her değiştiğinde yükleme onayı ister.

## Revit 2027'de ölçüm (25.12.2026)

Autodesk'in iki örnek projesi (Snowdon Towers, yapı 1.208 ve mimari 2.034 eleman) hem eklentinin okuyucusuyla okundu hem Revit'ten IFC4 olarak dışa aktarıldı, sonuçlar eleman eleman karşılaştırıldı.

| Varsayım | Sonuç |
|---|---|
| `GetExportId` = IFC GlobalId | IFC'ye çıkan 3.174 elemanın hepsi aynı kimliği taşıyor |
| Tip adı "Aile:Tip" | Yapı modelinde 1.188/1.188, mimaride 1.976/1.986 aynı |
| Hacim = net hacim | IFC geometrisinden hesaplanan toplamla fark: duvar %0,4, döşeme %0,04, kiriş %0,02, temel %0,9 |
| Alan: duvarda tek yüz, döşeme ve tavanda plan | Doğru. Temelde ise bütün yüzeylerin toplamı, bu yüzden temelin alanı gönderilmez |

Ölçümün gösterdikleri:

- Geometrisi olmayan 20 referans kolon ile yalnız boşluk açan 38 pencere ve 10 kapı sayılıyordu; IFC'ye çıkmayan bu elemanlar artık gönderilmiyor.
- Revit tekil temeli, kazığı ve radyeyi `IfcSlab`, duvar altı temeli `IfcFooting`, çaprazı `IfcMember`, giydirme cepheyi `IfcCurtainWall` yazıyor. Eklenti de böyle gönderiyor. Temelin `IfcFooting` sayılması istenirse Revit'te "Export to IFC As" parametresi doldurulmalı; bu iki yolu birlikte değiştirir.
- Parçalı bir döşeme IFC'de iki eleman, eklentide tek elemandır; toplam aynıdır.

Bilinen fark: Revit, "Building Story" işaretli olmayan kattaki elemanı IFC'de alttaki kata yazar, eklenti elemanın kendi katını gönderir. Karşılaştırma kata bölünmediği için sonucu etkilemez.

Okuma süresi: yapı modelinde sürenin neredeyse tamamı hacim (4,8 sn) ve kiriş kesim boyu (1,9 sn) sorgularıdır; Revit bunları her sorguda yeniden hesaplar. Tek seferde okumak Revit'i donduruyordu. Okuma artık 250 ms'lik adımlara bölünür: toplam süre biraz uzar (yaklaşık 9 sn), buna karşılık Revit kullanılabilir kalır. Bu sırada açık bir belge değişirse okuma durur, çünkü eski ve yeni ölçüler karışabilir.

Pencerede denenenler: yanlış parola, karşılaştırma, satırdan ve poza bağlı olmayanlardan eleman seçme, okurken pencereyi kapatma, okurken modeli değiştirme.
