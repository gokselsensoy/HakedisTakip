# İhale kontrolleri

İhale modülünün yaptığı her kontrol, kodu ve dayanağıyla burada durur. Kod: `src/Modules/Tender/Module/Checks/TenderChecker.cs`.

- Kontroller sabit kurallarla çalışır; yapay zekâ kullanılmaz ([ADR-010](adr/010-ihale-denetcisi-uygulama.md)). Aynı belge her zaman aynı sonucu verir.
- Bulgu, belgedeki sayfası ve aynen alıntısıyla gösterilir. Toplam ve okunamayan sayfa gibi tek satıra bağlanamayan bulgularda alıntı yoktur.
- Araç tespit eder; teklif fiyatı önermez, ihaleye girip girmeme kararı vermez. Bulgu çıkmaması belgede sorun olmadığı anlamına gelmez.

## Belge ve cetvel

| Kod | Önem | Kontrol |
|---|---|---|
| B1 | Uyarı | Metin içermeyen (taranmış) sayfalar kontrol edilmedi |
| B2 | Uyarı | Belgelerde birim fiyat teklif cetveli bulunamadı |
| C1, C2 | Hata | Miktar okunamıyor veya sıfır |
| C3 | Uyarı | Birim yazılmamış |
| C4 | Hata | Sıra numarası atlanmış |
| C5 | Uyarı | Aynı poz aynı tabloda birden çok kez |
| C6 | Uyarı | Aynı poz farklı birimlerle geçiyor |
| C7 | Hata | Şartnameye veya sözleşmeye eklenen listede miktar ya da birim farklı |

## Birim fiyat listesi

Pozlar, ihalede seçilen tarihte geçerli olan listeyle karşılaştırılır. Liste yüklenmemişse bu kontroller yapılmaz.

| Kod | Önem | Kontrol |
|---|---|---|
| K1 | Uyarı | Cetveldeki birim listedekinden farklı |
| K2 | Bilgi | Tanım listedekine benzemiyor |
| K3 | Bilgi | Poz listede yok |

## Birim fiyat tarifleri

Tarif, poz numarasıyla başlayan satırdır. Cetveldeki kodlu pozların en az üçte biri belgelerde tarif edilmişse bölüm var sayılır; yoksa bu kontroller yapılmaz. "…00" ile biten grup tarifleri ve "800.101-102" gibi aralıklar kapsadıkları pozlar için geçerlidir.

| Kod | Önem | Kontrol |
|---|---|---|
| T1 | Uyarı | Cetveldeki pozun tarifi yok; aynı adlı tarif başka numaradaysa o da gösterilir |
| T2 | Uyarı | Tarifi olan iş cetvelde yok: fiyat verilmeyen iş olabilir |
| T3 | Hata | Cetveldeki birim, tarifteki ölçü biriminden farklı |
| T4 | Bilgi | Numara aynı, iş adı farklı görünüyor |

## Şartname ve sözleşme

20 bilgi aranır: teklif türü, kısmi teklif, geçerlilik süresi, geçici ve kesin teminat, sınır değer ve N katsayısı, fiyat farkı, avans, süre, gecikme cezası ve üst sınırı, ödeme süresi, alt yüklenici, iş deneyimi, benzer iş, fiyat dışı unsur, teminat süresi, miktar artışı sınırı. Madde numarası belgeden belgeye kaydığı için madde **başlığı** esas alınır. Bulunamayan bilgi "Bulunamadı" yazar, tahmin edilmez.

| Kod | Önem | Kontrol |
|---|---|---|
| M1 | Hata | Aynı bilgi idari şartnamede ve sözleşme tasarısında farklı |
| M2 | Uyarı | Benzer iş tanımı boş bırakılmış |

## Teklif

| Kod | Önem | Kontrol |
|---|---|---|
| F1 | Hata | Miktar × birim fiyat, yazılan tutara eşit değil |
| F2 | Hata | Kalemlerin toplamı, yazılan toplama eşit değil |
| F3 | Hata | Birim fiyat yazılmamış |
| F4, F5 | Hata | İdarenin miktarı veya birimi değiştirilmiş |
| F6, F7 | Hata | Kalem eksik veya fazladan eklenmiş |
| F8 | Uyarı | Fiyat dışı unsur oranı kullanıcının girdiği aralığın dışında |
| F9 | Uyarı | Fiyat dışı unsur olarak girilen poz teklifte yok |

**Dayanak.** Çarpım veya toplam hatası bulunan teklif düzeltilmez, değerlendirme dışı bırakılır (4734 sayılı Kanun md. 37 ve Kamu İhale Genel Tebliği 16.5.1). İstisna: yalnız elektronik tablo yuvarlamasından doğan, toplamın **binde birini** aşmayan ve teklif sıralamasını değiştirmeyen fark (Tebliğ 16.5.3). F2 bu sınırın hangi tarafında kalındığını yazar; sıralamayı araç bilemez.

Fiyat dışı unsur oranı virgülden sonra iki hanede kesilir, yuvarlanmaz (incelenen ilanlardaki hesap). İdare farklı bir hesap yazmışsa ilan esas alınmalıdır.

> Bu kaynaklar uzman bir hukukçu tarafından doğrulanmadı. Teklif vermeden önce mevzuatın güncel hali kontrol edilmelidir.

## Model karşılaştırması

Cetveldeki miktarlar, ihaleyle **aynı projedeki** IFC modellerinden çıkan metrajla karşılaştırılır. Kod: `src/Modules/Tender/Module/Checks/ModelComparer.cs`. Sonuç bulgulara eklenmez ve saklanmaz; ayrı sekmede her seferinde güncel eşleme ve ölçü kurallarıyla hesaplanır.

| Durum | Anlamı |
|---|---|
| Uyumlu | Fark, cetvel miktarının kabul edilen oranı içinde. Varsayılan %5 bizim seçimimizdir, bir mevzuat sınırı değildir |
| Cetvelde az / fazla | Fark bu orandan büyük |
| Cetvelde yok | Modelde metrajı çıkan poz cetvelde yok |
| Modelde yok | Cetveldeki poz modelden çıkmıyor (kazı, boya gibi çizilmeyen işler) |
| Karşılaştırılamadı | Birim farklı, miktar okunamadı veya cetvelde poz numarası yok |

- Eşleştirme yalnız poz numarasıyladır. Aynı grupta (ilk beş hane) ve aynı birimde başka poz varsa not düşülür, miktarlar birleştirilmez.
- Aynı poz cetvelde veya modellerde birkaç kez geçiyorsa miktarları toplanır. Bir modelin yalnız bir revizyonu seçilebilir, yoksa bina iki kez sayılırdı.
- Ton ve kg birbirine çevrilir; başka birim çevrilmez.
- Tutar farkı = (model − cetvel) × teklif birim fiyatı. Teklif yoksa ihalede seçilen tarihin liste fiyatı kullanılır. Aynı poza farklı fiyatlar verildiyse tutar yazılmaz.
- Modelin poza bağlanmamış ve uyarılı eleman sayısı sonuçla birlikte gösterilir: model eksikse fark cetvelden değil modelden gelir.

## Sözleşmeye aktarma

Teklifte hata yoksa kalemler, aynı projedeki **kalemsiz bir taslak sözleşmeye** aktarılır; sözleşmeyi kullanıcı aktifleştirir. Aynı fiyatla birkaç bölümde geçen poz tek kalemde toplanır. Fiyatı veya birimi farklı tekrarlar `15.150.1006 (2)` diye ayrılır, çünkü sözleşmede poz numarası benzersizdir. Aktarılan ihale artık değiştirilemez.
