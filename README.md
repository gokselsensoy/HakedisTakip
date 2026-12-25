# HakedisTakip

İnşaat projelerinde **ana yüklenici ile taşeronlar arasındaki hakedişleri** (aylık ilerleme ödemelerini) takip eden bir web uygulaması: .NET 10 API + React arayüzü. Sözleşme kalemlerini, her dönem yapılan imalatı, kesintileri ve onay sürecini yönetir; hakediş raporunu Excel ve PDF olarak üretir. **IFC modelinden poz bazında metraj** çıkarır ve iki tasarım revizyonu arasındaki **maliyet farkını** gösterir. İhale aşamasında **cetvel, tarif, şartname ve teklif arasındaki uyumsuzlukları** sayfası ve alıntısıyla bulur. Onaylanan hakedişin **ödemesini, vadesini ve teminat iadesini** sözleşme kapanana kadar izler.

> **EN:** A .NET 10 + React web app for tracking subcontractor progress payments (*hakediş*) on construction projects: unit-price contracts with bill-of-quantities items, cumulative quantity entry per period, VAT / withholding / retention deductions, a multi-step approval workflow, price adjustment, change orders and Excel/PDF payment reports. It also reads IFC models (IFC2x3/IFC4), maps elements to Turkish unit-price items, computes formwork from geometry, and prices the difference between two design revisions with a 3D diff viewer. A deterministic tender checker cross-checks the bill of quantities, item descriptions, tender conditions and the priced offer, quoting the page for every finding. Payments are tracked to contract close-out: due dates, pre-payment document checks, retention release, final account and a draft UBL-TR e-invoice. Backend built with DDD, CQRS (MediatR), EF Core and PostgreSQL; frontend with React, TypeScript, Mantine and TanStack Query.

[![CI](https://github.com/gokselsensoy/HakedisTakip/actions/workflows/ci.yml/badge.svg)](https://github.com/gokselsensoy/HakedisTakip/actions/workflows/ci.yml) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![React](https://img.shields.io/badge/React-19-61DAFB) ![TypeScript](https://img.shields.io/badge/TypeScript-7-3178C6) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791) ![Architecture](https://img.shields.io/badge/architecture-modular%20monolith-informational)

![Hakediş ekranı: kümülatif miktar girişi, kesintiler ve icmal](docs/images/ui-hakedis-detay.png)

## Hakediş nedir?

İnşaatta taşeron, işin tamamını bitirdikten sonra değil, **her ay o ay yaptığı iş kadar** ödeme alır. Bu ödeme belgesine *hakediş* denir. Süreç şöyle işler:

1. Sözleşmede her iş kalemi bir **poz numarası, birim, birim fiyat ve miktarla** tanımlanır (ör. *C30 hazır beton, m³, 3.200 ₺, 400 m³*).
2. Her dönem sonunda sahada ölçülen **kümülatif** (başlangıçtan bugüne toplam) miktar girilir. Bu dönemin miktarı = kümülatif − önceki hakedişteki kümülatif.
3. İş tutarına KDV eklenir (tahakkuk); stopaj, damga vergisi, KDV tevkifatı, avans mahsubu, gecikme cezası, teminat ve malzeme mahsubu gibi kesintiler düşülür → **ödenecek tutar**.
4. Hakediş kontrol edilir, gerekirse düzeltme için reddedilir, onaylanınca kilitlenir ve ödeme ona göre yapılır.

Bu proje, çoğu şirkette hâlâ Excel dosyalarıyla yürüyen bu süreci kurallarıyla birlikte bir uygulamaya taşır.

## Bir işin baştan sona hikâyesi

Demo firmasında ihalesinden ödemesine kadar tamamlanmış bir örnek iş vardır. Giriş ekranında bir rol seçince açılan **Demo turu** onu altı adımda gezdirir (yaklaşık 5 dakika):

ihale dosyası kontrolü → sözleşme → IFC modelinden metraj → tasarım değişikliğinin maliyeti → 1. hakediş ve ödemesi → onay bekleyen 2. hakediş

![Demo turu: ihaleden ödemeye altı adım](docs/images/ui-tur.jpg)

Kendi bilgisayarınızda denemek için [Kurulum](#kurulum) yeterlidir; herkese açık bir demo sunucusu henüz yok. Kurum, miktar ve fiyatlar uydurmadır. Sesli anlatım metni: [docs/demo-senaryosu.md](docs/demo-senaryosu.md).

### Vaka 1: Aynı işi iki kez ödememek (hakediş)

![Onay bekleyen hakediş, modelden gelen metraj ve ödeme](docs/images/vaka-hakedis.gif)

- **Problem.** Taşeronun aylık ödemesi çoğu şirkette Excel'de hesaplanır. Önceki aydan devir, kesinti oranları ve sonradan değişen miktarlar elle taşındıkça hata birikir.
- **Karar.** Hesap, yan etkisi olmayan tek bir fonksiyondadır; ekran, Excel, PDF ve e-fatura taslağı aynı sonucu gösterir. "Önceki" değerler yalnız son onaylı hakedişten gelir, onaylı hakediş değiştirilemez ([ADR-007](docs/adr/007-para-yuvarlama.md), [ADR-011](docs/adr/011-odeme-ve-kapanis.md)).
- **Ölçüm.** Beklenen değerleri elle hesaplanmış 17 senaryo ve rastgele girdili değişmez testleri. Örnek işte 40×40 kolon ilk ay 0,456 m³ ödenir; kolon 60×60 olunca ikinci aya yalnız 0,570 m³ fark gelir. Bu bir entegrasyon testidir.

### Vaka 2: Tasarım değişikliğinin fiyatı (IFC metraj)

![Modelden metraj, 3B görünüm ve revizyon farkı](docs/images/vaka-metraj.gif)

- **Problem.** Yeni bir çizim geldiğinde "bu değişiklik kaç lira?" sorusunun cevabı metrajı baştan çıkarmayı gerektirir.
- **Karar.** Elemanlar kimlikleriyle (GlobalId), kimlik değişmişse konumlarıyla eşleştirilir; şüpheli çifte kullanıcı karar verir. Geometri ayrı ve isteğe bağlı bir Python servisindedir, kapalıyken modeldeki miktarlar kullanılır ([ADR-003](docs/adr/003-ifc-geometri-python-sidecar.md), [ADR-006](docs/adr/006-ifc-eleman-eslemesi.md), [ADR-009](docs/adr/009-modelden-metraj-uygulama.md)).
- **Ölçüm.** Örnek iki revizyonda değişen eleman kümesi IfcOpenShell `ifcdiff` ile aynı, değişen on elemanın tutarı elle hesapla aynı. 138 eleman 1,3 saniyede, 1.524 eleman 12,4 saniyede işlenir. Gerçek bir Revit dosyası, kendi modelimizde görünmeyen beş sorunu ortaya çıkardı: [Revit denemesi](#gerçek-bir-revit-dosyasıyla-deneme). [Ayrıntı](#modelden-metraj-ifc)

### Vaka 3: Teklifi vermeden önce bulunan hata (ihale)

![İhale bulguları, şartname bilgileri ve sözleşme](docs/images/vaka-ihale.gif)

- **Problem.** Çarpım hatası olan teklif ihalede düzeltilmez, elenir. Cetveldeki eksik satır veya şartname ile sözleşme arasındaki çelişki de çoğu zaman işi aldıktan sonra fark edilir.
- **Karar.** Yapay zekâ yerine sabit kurallar: her bulgu belgenin sayfasına ve alıntısına dayanır, belge dışarı gönderilmez ([ADR-005](docs/adr/005-ihale-denetcisi-cikarim-hatti.md), [ADR-010](docs/adr/010-ihale-denetcisi-uygulama.md)).
- **Ölçüm.** Kurumların yayımladığı 10 belgede 360 cetvel satırının tamamı, aranan 80 şartname bilgisinin 77'si doğru okundu. Kurallar bu belgelerin çoğuna bakılarak geliştirildi; sayı bağımsız bir doğruluk oranı değildir. [Ayrıntı](#ölçüm)

Bütün kararlar: [ADR dizini](docs/adr/README.md).

## Özellikler

- **Firmalar ve roller:** her firma yalnız kendi verisini görür. Yönetici, proje müdürü, teknik ofis, şantiye ve finans rolleri; hakedişi yalnız yönetici ve proje müdürü onaylar.
- **Birim fiyat kataloğu:** tarihli poz listeleri Excel veya CSV'den yüklenir. Sözleşmeye kalem eklerken poz, sözleşme tarihinde geçerli fiyatıyla önerilir. Depodaki örnek liste **temsilidir**, resmî birim fiyat değildir.
- **Projeler ve taşeronlar:** proje kodu ve taşeron vergi numarası firma içinde tekil; vergi no 10 (VKN) veya 11 (TCKN) haneli olmalı.
- **Birim fiyatlı sözleşmeler:** poz bazında kalemler ve sözleşmeye özgü **hesap profili**: özel taşeron veya kamu yapım işi; KDV tevkifatı (belirlenmiş alıcı / 5 M TL eşiği), stopaj, damga vergisi, teminat, avans ve gecikme cezası. Sözleşme taslakken düzenlenir, aktifleştirilince kalemleri kilitlenir.
- **Hakedişler:** dönem bazında kümülatif miktar girişi, önceki/bu dönem/toplam miktar ve tutarların otomatik hesabı, kurallardan otomatik kesintiler (stopaj, damga, tevkifat, avans mahsubu, gecikme cezası, teminat) ve elle kesintiler (malzeme/gider mahsubu, SGK ve vergi borcu, ceza, diğer).
- **Fiyat farkı:** kamu yapım işlerinde endeks tablosu, ağırlıklar ve iş programıyla `F = An × B × (Pn − 1)`. Endeks yayımlanmadıysa fark sonraki hakedişe kalır.
- **İş artışı ve eksilişi:** gerekçeli değişiklik taslağı → onay → güncel sözleşme bedeli. Artış sınırı ve yapılmış miktar denetlenir.
- **Metraj cetveli ve kanıt:** adet × en × boy × yükseklik satırları (elle, Excel'den veya modelden) ve hakedişe eklenen ataşman, fotoğraf, belge.
- **Onay akışı:** sözleşmede seçilen bir–dört aşama (saha → teknik ofis → proje müdürü → finans); reddedilen hakediş gerekçesiyle taslağa döner. Onaylanınca SignalR ile anlık bildirim gönderilir.
- **Ödeme takibi:** onaylı hakedişin son ödeme günü, aranan belgeleri (fatura, SGK, bordro…) ve kısmi ödemeleri. Belge eksikse ödeme kaydedilmez, vadesi geçen menüde görünür. Uygulama para göndermez.
- **Kesin hakediş ve teminat iadesi:** kabul tarihleri girildikçe kesilen teminatın iade edilebilir kısmı açılır; kesin hakediş onaylanınca sözleşme kapanır.
- **E-fatura taslağı:** taşeronun keseceği faturanın tevkifatlı UBL-TR XML'i. İmzasızdır ve GİB'e gönderilmez.
- **Ödeme raporu:** proje bazında ödenen, bekleyen, vadesi geçen tutar ve teminat bakiyesi.
- **İşlem kaydı:** hakediş modülündeki her işlem, birbirine özetle bağlı ve veritabanında değiştirilemeyen kayıtlarla tutulur.
- **Davet:** kullanıcı bağlantıyla davet edilir ve birden çok firmada çalışabilir.
- **Hakediş raporu (Excel / PDF):** icmal (özet + imza alanları) ve yapılan işler listesi. Onaylanmamış hakedişlerde "TASLAK" uyarısı basılır.
- **Web arayüzü:** sözleşme ve kalem yönetimi, hakediş açma, kümülatif miktar girişi (bu dönem miktarı ve tutarı yazarken anlık hesaplanır, sözleşme miktarı aşılınca uyarır), kesintiler, onaya gönderme / onaylama / gerekçeyle reddetme ve rapor indirme.
- **Türkçe / İngilizce hata mesajları:** her iş kuralı ihlali sabit bir hata koduyla ve `Accept-Language` başlığına göre yerelleştirilmiş mesajla döner.

## Modelden metraj (IFC)

*"Bu tasarım değişikliği metrajı ve maliyeti ne kadar etkiledi?"*

![Revizyon farkı: eklenen yeşil, silinen saydam kırmızı, değişen turuncu](docs/images/ui-revizyon-farki.jpg)

1. IFC dosyası projeye **revizyon** olarak yüklenir. .NET tarafı (xBIM) elemanları, katları, malzemeyi ve modele yazılı miktarları okur; Python servisi (IfcOpenShell) hacmi, yüzeyleri ve **kalıp alanını** geometriden hesaplar.
2. Elemanlar ÇŞB pozlarına bağlanır: tip eşlemesi → modeldeki sınıflandırma kodu → genel kurallar. Bağlanamayanlar **eksik kalem** listesine düşer.
3. Modelin metraja uygunluğu buildingSMART **IDS** kurallarıyla puanlanır; modeldeki hacim geometriyle uyuşmuyorsa uyarı verilir.
4. Sonuç kat ve poz bazında **metraj cetveli** (Excel) ve tıklanınca pozunu gösteren **3B görünümdür.**
5. İki revizyon karşılaştırılır: eklenen, silinen, değişen eleman ve **Δ miktar × birim fiyat.** Kimliği (GlobalId) değişmiş ama yeri aynı olan elemanlar kullanıcıya sorulur.
6. Onaylanan revizyon, sözleşmede **iş değişikliği taslağı** açar; metrajı hakediş cetveline kat kat alınır.
7. Eksik kalemler, şüpheli miktarlar ve revizyon farkı **BCF** dosyası olarak tasarımcıya gönderilir (aşağıda).

Kurallar: [docs/metraj-kurallari.md](docs/metraj-kurallari.md) · Örnek modeller: [datasets/ifc](datasets/ifc/README.md)

### Doğrulama

Fark sonucu, örnek iki revizyonda IfcOpenShell `ifcdiff` ile eleman kümesi düzeyinde aynıdır (2 eklenen, 2 silinen, 6 değişen). Değişen on elemanın tutarı elle hesapla karşılaştırıldı (temsilî fiyatlar: beton 3.200 ₺/m³, donatı 33.800 ₺/ton, kalıp 560 ₺/m², duvar 610 ₺/m²):

| Eleman | Değişiklik | Elle hesap | Programın bulduğu |
|---|---|---|---:|
| Kolon S-Z-6 | 40×40 → 60×60 | 0,57 m³ beton + 0,080 ton + 2,28 m² kalıp | +5.804,80 ₺ |
| Kiriş K-Z-4, 5, 12, 13 | kolon büyüyünce 10 cm kısaldı | −0,009 m³ − 0,001 ton − 0,095 m² (her biri) | −115,80 ₺ |
| Döşeme DS-Z | komşu kolon ve kirişler değişti | −0,1 m² kalıp | −56,00 ₺ |
| Duvar D-Z-3 | silindi | −4,60 × 2,50 = −11,5 m² | −7.015,00 ₺ |
| Duvar D-1-1 | pencere açıldı | −1,50 × 1,20 = −1,8 m² | −1.098,00 ₺ |
| Kiriş K-2-1 | aynı yere yeniden çizildi | 0 (aynı eleman olarak onaylanınca) | 0,00 ₺ |
| Pencere P-1-1 | eklendi | poza bağlı değil → eksik kalem | — |

### Süre ve bellek

`python workers/aec-worker/benchmark.py`, geliştirme bilgisayarında (Windows 11), geometri + IDS denetimi:

| Eleman | Dosya | Süre | Bellek |
|---:|---:|---:|---:|
| 138 | 0,2 MB | 1,3 sn | 97 MB |
| 516 | 0,7 MB | 4,1 sn | 102 MB |
| 1.524 | 2,1 MB | 12,4 sn | 115 MB |

Süre eleman sayısıyla doğru orantılı artar. Örnek bina basit prizmalardan oluşur; karmaşık geometrili gerçek modelde eleman başına süre daha uzun olur.

### Tasarımcıya BCF ile bildirme

BCF, BIM programlarının ortak not dosyasıdır (buildingSMART). *Tasarımcıya BCF* düğmesi, programın bulduğu sorunları BCF 2.1 dosyası olarak indirir. Tasarımcı dosyayı BCF okuyan bir programda açar; ilgili elemanlar seçili ve kamera onlara dönük gelir.

- **Metraj sayfasından:** modelde eksik bilgi, poza bağlanamayan tipler, tutarsız veya eksik miktarlar.
- **Revizyon farkı sayfasından:** eklenen, silinen ve değişen elemanlar, poz bazında miktar farkıyla.
- Aynı tipin aynı sorunu tek konudur: Revit denemesindeki 470 elemanlık model 29 konu üretti.
- Dosya firma dışına gideceği için **birim fiyat ve tutar içermez.**

> Dosyalar IfcOpenShell'in `bcf` kütüphanesiyle açılarak denetlendi; seçilen elemanların hepsi ilgili IFC dosyasında bulundu. Revit, ArchiCAD, Solibri gibi programlarda henüz açılmadı (Revit 2027 kurulumunda BCF dosyası açan bir araç bulunamadı, ayrı eklenti gerekir). Ekran görüntüsü (snapshot) eklenmez.

### Revit eklentisi

İhale cetveli ile model arasındaki farkı, IFC dışa aktarmadan Revit 2027'nin içinde gösterir.

![Revit içinde cetvel ve model karşılaştırması: beton satırına tıklanınca 218 eleman seçili](docs/images/revit-eklenti.jpg)

1. Eklenti açık modeldeki elemanların tipini, katını, malzemesini, hacim, alan ve uzunluğunu sunucuya gönderir. Modelde değişiklik yapmaz.
2. Sunucu miktarı IFC metrajıyla aynı kurallarla hesaplar ve cetvelle karşılaştırır. Gönderilen elemanlar kaydedilmez.
3. Satıra tıklanınca o satırın elemanları Revit'te seçilir. Poza bağlanmamış elemanlar da tek düğmeyle seçilir.

**Deneme.** Autodesk'in Snowdon Towers örnek projesinde (yapı ve mimari model), Revit'in IFC'ye yazdığı 3.174 elemanın hepsi eklentinin gönderdiği kimlikle eşleşti; hacim toplamları IFC geometrisiyle en çok %0,9 ayrıldı. Görseldeki cetvel deneme verisidir. Ölçüm ve kararlar: [ADR-012](docs/adr/012-revit-eklentisi.md).

**Sınırlar.**
- Kalıp alanı geometri hesabı istediği için eklentide çıkmaz; bu satır "modelde yok" değil "karşılaştırılamadı" görünür.
- Revit hacmi her sorguda yeniden hesapladığı için 1.188 eleman yaklaşık 9 saniyede okunur. Okuma küçük adımlarla ilerler, bu sürede Revit kullanılabilir. Model okunurken değişirse karşılaştırma durur.
- Eklenti imzasızdır; Revit yüklerken onay ister. Yalnız Revit 2027'de denendi.
- Parola saklanmaz. Revit ise kendi günlük dosyasına pencerelerdeki metinleri yazar: sunucu adresi, e-posta ve tıklanan satırlar orada görünür, parola görünmez.

**Kurulum** (Revit 2027 ve .NET 10 SDK gerekir, Revit kapalıyken):

```powershell
dotnet build src/Addins/Revit/Plugin -t:Install
```

Revit başka klasördeyse sonuna `"-p:RevitPath=D:\Autodesk\Revit 2027"` eklenir. Düğme "Add-Ins" sekmesinde "Cetvelle karşılaştır" adıyla çıkar.

### Gerçek bir Revit dosyasıyla deneme

Kendi ürettiğimiz model temizdir; gerçek dosyalar değildir. Bu yüzden uygulama, Revit 2021'den dışa aktarılmış bir taşıyıcı sistem modeliyle de denendi: [`Ifc4_Revit_STR.ifc`](https://github.com/youshengCode/IfcSampleFiles) (IFC4, 10,8 MB, 470 yapı elemanı ve 3.680 donatı çubuğu). Dosya bize ait değildir ve açık bir lisansı görünmediği için bu depoda yoktur.

**Nasıl kullanıldı**

1. *Modeller → Yeni model* ile bir model açılıp dosya "Rev A" olarak yüklendi. Okuma ve geometri hesabı 12,6 saniye sürdü.
2. İlk açılışta yalnız beton sınıfı yazılı 4 temel poza bağlandı. Gerisi kaybolmadı, tip tip "Eksik kalemler" listesine düştü.

   ![Eksik kalemler: poza bağlı olmayan eleman tipleri](docs/images/revit-eksik-kalemler.jpg)

3. *Poz bağla* ile yedi beton tipi pozlara eşlendi (C30/37 bizim varsayımımızdır, dosyada yazmıyor). Eşleme tipe kaydedildiği için sonraki revizyonda yeniden yapılmaz.
4. Sonuç: 92,0 m³ beton, 81,8 m² kalıp. Çelik ve ahşap tipler bilerek bağlanmadı.

   ![Poz bazında metraj](docs/images/revit-metraj.jpg)

5. 3B görünümde metraja girmeyen kısımlar kırmızıdır; burada çelik ve ahşap çatı ile yürüyüş platformu.

   ![3B görünüm: gri betonarme metrajda, kırmızı çelik ve ahşap değil](docs/images/revit-3b.jpg)

**Projeye katkısı.** Dosya beş sorunu ortaya çıkardı; hepsi düzeltildi:

| Dosyada görülen | Düzeltilmeseydi | Şimdi |
|---|---|---|
| Duvar hacmi mm³ sayısıyla ama m³ birimiyle yazılı: 12.670.579.600 m³ | Poza bağlanan duvar milyar kat fazla çıkardı | On kattan büyük fark birim hatası sayılır, geometriden 12,671 m³ alınır |
| Döşemede net alan (90,57 m²) brüt alandan (38,46 m²) büyük | Plan alanı 2,4 kat fazla | Net alan kullanılmaz, uyarı verilir |
| Zemin döşemesinin hacmi yalıtım ve blokajı da içeriyor | Beton 2,2 kat fazla | Uyarı verilir; çarpanla yalnız beton alınır |
| Beton sınıfı "35 MPa" diye yazılı | Eleman eksik kalemde kalırdı | C35/45 olarak okunur |
| 3.680 donatı çubuğu geometri servisinde boşuna işleniyor | 31 saniye | 14 saniye |

![Duvarlarda birim hatası uyarısı](docs/images/revit-uyarilar.jpg)

Elle kontrol: 450×450 kolon, 0,45 × 0,45 × 3,00 = 0,608 m³ beton ve 4 × 0,45 × 3,00 = 5,40 m² kalıp; döşeme 38,46 m² × 0,25 m = 9,61 m³. Programın sonucu aynı.

**Hâlâ eksik:** modeldeki donatı çubukları (yaklaşık 4,2 ton) okunmaz, donatı kg/m³ oranından gelir. Dosyada kat bilgisi olmadığı için kat kat metraj çıkmaz. Tek dosyayla yapılan deneme genel doğruluk ölçüsü değildir.

> ArchiCAD dışa aktarımıyla henüz denenmedi. Ölçü kuralları (boşluk düşme, kalıp teması, donatı oranı) resmî metinle doğrulanmadı ve ekranda böyle işaretlidir.

## İhale kontrolü

*"Teklifi vermeden önce belgelerde gözden kaçan ne var?"*

![Bulgular: sayfa ve alıntısıyla uyumsuzluklar](docs/images/ui-ihale-bulgular.jpg)

1. Birim fiyat teklif cetveli (PDF veya Excel), idari şartname, sözleşme tasarısı ve birim fiyat tarifleri yüklenir.
2. Program cetveli satır satır okur ve şunları arar: atlanmış sıra, tarifi olmayan poz, cetvelde olmayan iş, birim ve miktar uyuşmazlığı, şartname ile sözleşme arasındaki çelişki.
3. Şartnameden 20 bilgi (süre, teminat, ceza, avans, fiyat farkı…) alıntısıyla çıkarılır.
4. Fiyatlanmış teklif yüklenince çarpım, toplam, eksik fiyat, değişmiş miktar ve fiyat dışı unsur oranları denetlenir.
5. Cetveldeki miktarlar, projenin IFC modelinden çıkan metrajla poz poz karşılaştırılır (aşağıda).
6. Hatasız teklifin kalemleri taslak sözleşmeye aktarılır; hakediş oradan devam eder.

Sabit kurallarla çalışır, yapay zekâ kullanmaz ve belgeyi dışarı göndermez. Kurallar: [docs/ihale-kontrolleri.md](docs/ihale-kontrolleri.md) · Örnek ihale: [datasets/ihale](datasets/ihale/README.md)

### Cetvel ile modelin karşılaştırılması

*"İdarenin yazdığı miktar, projede gerçekten çizilenle aynı mı?"*

![Cetvel ile model: az, fazla, unutulmuş ve uyumlu pozlar](docs/images/ui-ihale-model.jpg)

- **Cetvelde az / fazla:** miktar farkı kabul edilen orandan (varsayılan %5, değiştirilebilir) büyük. Tutar farkı teklifteki birim fiyatla, teklif yoksa birim fiyat listesiyle hesaplanır.
- **Cetvelde yok:** modelde metrajı çıkan iş cetvelde yazmıyor; unutulmuş veya başka poz numarasıyla yazılmış olabilir.
- **Modelde yok:** kazı ve boya gibi modele çizilmeyen işler. Bu bir hata değildir.

Statik ve mimari gibi birden çok model birlikte seçilebilir. Sonuç, kontrol raporunun Excel dosyasına ayrı sayfa olarak eklenir. Demoda "Konut bloğu kaba inşaatı (miktar kontrolü)" ihalesinde denenebilir.

> Eşleştirme yalnız poz numarasıyladır. Karşılaştırma uydurma örnek verilerle denendi; elimizde hem cetveli hem IFC modeli olan gerçek bir ihale yok. Fark, cetvelin yanlış olduğunu tek başına göstermez: modelde çizilmemiş veya poza bağlanmamış eleman da fark yaratır.

### Ölçüm

Kurumların kendi sitelerinde yayımladığı 10 belgeyle ölçüldü. Belgeler depoda değildir; adresleri, SHA-256 özetleri ve beklenen değerler [etiketler.json](tools/TenderEval/etiketler.json) dosyasındadır.

| Belge | Geliştirmede görüldü | Cetvel satırı | Şartname bilgisi: doğru / yanlış / kaçan |
|---|---|---:|---:|
| ODTÜ Kuzey Kıbrıs, cami inşaatı | evet | 242 / 242 | 15 / 0 / 0 |
| Sarıcan, idari şartname ve sözleşme | evet | 9 / 9 | 18 / 0 / 0 |
| Uşak, kömür alımı şartnamesi | evet | 2 / 2 | 13 / 0 / 1 |
| Aliağa Belediyesi, park ilanı | evet | — | 11 / 0 / 0 |
| Akdeniz Üniversitesi, GES sözleşmesi | evet | — | 5 / 0 / 2 |
| Doğuş Üniversitesi, havalandırma cetveli | evet | 37 / 37 | — |
| Gedik Üniversitesi, iki basketbol sahası cetveli | evet | 20 / 20 | — |
| Ankara Üniversitesi, park teklif cetveli | **hayır** | 18 / 18 | — |
| Ankara Üniversitesi, park idari şartnamesi | **hayır** | 32 / 32 | 15 / 0 / 0 |

**Bu tablo bağımsız bir doğruluk ölçümü değildir.** Kurallar ilk sekiz satırdaki belgelere bakılarak geliştirildi, beklenen değerleri de geliştiren belirledi. Bağımsız sayılabilecek tek veri son iki satırın *ilk* sonucudur: cetvel ilk denemede tam okundu. Şartnamenin yazı tipi Türkçe harfleri bozuk kodladığı için ilk denemede yalnız 10 bilgi bulundu; harf düzeltmesinden sonra 14, eksik bir kalıp eklenince 15 oldu. Yeni bir belgede kaçak beklenmelidir.

## İş kuralları

Kurallar domain katmanında, entity'lerin içinde uygulanır; API'den hangi yolla gelinirse gelinsin atlanamaz.

| Kural | Hata kodu |
|---|---|
| Sadece **aktif** sözleşmeye hakediş yapılabilir | `SOZLESME_AKTIF_DEGIL` |
| Kalemi olmayan sözleşme aktifleştirilemez; aktif sözleşmenin kalemleri değişmez | `SOZLESME_KALEMI_YOK`, `SOZLESME_TASLAK_DEGIL` |
| Bir sözleşmede aynı poz numarası iki kez kullanılamaz | `POZ_NO_TEKRAR` |
| Önceki hakediş onaylanmadan yenisi açılamaz (aynı anda tek açık hakediş) | `ONCEKI_HAKEDIS_ONAYLANMAMIS` |
| Yeni dönem, önceki dönemin bitişinden sonra başlamalı | `HAKEDIS_DONEM_GECERSIZ` |
| Kümülatif miktar sözleşme miktarını aşamaz; fazlası için iş artışı onaylanmalı | `SOZLESME_MIKTARI_ASILDI` |
| Onaylı iş artışı sözleşmedeki sınırı aşamaz | `IS_ARTISI_LIMITI` |
| Bir poz, yapılmış miktarın altına indirilemez | `EKSILIS_YAPILAN_ISI_ASIYOR` |
| Kümülatif miktar azaltılabilir: önceki dönemdeki fazla ölçümün düzeltilmesi | — |
| Sadece taslak hakediş düzenlenebilir; onaylanan hakediş kilitlenir | `HAKEDIS_DUZENLENEMEZ` |
| Hiç imalat veya kesinti girilmemiş hakediş onaya gönderilemez | `HAKEDIS_BOS` |
| "Önceki" değerler her zaman **son onaylı** hakedişten alınır | — |
| Sözleşme oranları hakediş açılırken kopyalanır (snapshot); sonradan değişse bile eski hakediş etkilenmez | — |
| Tutarlar kalem bazında 2 haneye yuvarlanır (yarımlar sıfırdan uzağa) | — |
| Avans tanımlı sözleşmede avans mahsubu otomatiktir, elle eklenemez | `AVANS_MAHSUBU_OTOMATIK` |
| Gecikme günü yalnız sözleşmede günlük ceza oranı tanımlıysa girilebilir | `GECIKME_CEZASI_TANIMSIZ` |

| Kesin hakediş, gereken kabul tarihleri girilmeden açılamaz; sonrasında yeni hakediş açılamaz | `KESIN_HAKEDIS_KOSULU_EKSIK`, `SOZLESME_KAPANDI` |
| Fiyat farkı kesinleşmemiş dönem varken kesin hakediş onaya gönderilemez | `KESIN_HAKEDIS_FIYAT_FARKI_EKSIK` |
| Aranan belge eksikse ödeme kaydedilemez; ödemeler ödenecek tutarı aşamaz | `ODEME_ON_KOSULU_EKSIK`, `ODEME_KALANI_ASIYOR` |
| Teminat, kabul tarihlerinin izin verdiğinden fazla iade edilemez | `TEMINAT_IADESI_FAZLA` |

### Hesap motoru

Hakediş hesabı `src/Modules/ProgressPayment/Domain/Hesaplama/HakedisHesaplayici.cs` içinde yan etkisi olmayan bir fonksiyondur: girdi (hesap profili, önceki/kümülatif iş tutarı, ilk bedel, gecikme günü, elle kesintiler) → icmal. Ekran, Excel ve PDF aynı icmal satırlarını gösterir; hiçbir tutar iki yerde hesaplanmaz.

```
C = kümülatif iş − önceki iş     F = fiyat farkı     D = (C + F) × KDV     E = C + F + D (tahakkuk)
Ödenecek = E − (stopaj + damga + tevkifat + SGK/vergi borcu + avans mahsubu + gecikme cezası + teminat + diğer)
```

Her kural, formülü ve kaynağı: [docs/hesap-kurallari.md](docs/hesap-kurallari.md). Yuvarlama: [ADR-007](docs/adr/007-para-yuvarlama.md).

> **Uyarı:** Mevzuat kuralları ikincil kaynaklara dayanır ve mali müşavir kontrolünden geçmedi. Uygulama bir portföy çalışmasıdır; gerçek bir hakedişte kullanmadan önce kuralları SMMM/YMM'nize teyit ettirin.

## Ekran görüntüleri

**Sözleşme:** birim fiyat cetveli ve dönem dönem hakedişler

![Sözleşme detayı](docs/images/ui-sozlesme-detay.png)

**Ödemeler:** firma genelinde bekleyen, vadesi geçen ve ödenen tutarlar

![Ödemeler sayfası](docs/images/ui-odemeler.jpg)

**Hakediş raporu (PDF):** icmal ve yapılan işler listesi. Bu dönem sütunları, kontrol eden kişinin ilk baktığı yer olduğu için vurgulanır.

![Hakediş raporu: icmal sayfası](docs/images/rapor-icmal.png)

![Hakediş raporu: yapılan işler listesi](docs/images/rapor-yapilan-isler.png)

## Mimari

Tek uygulama olarak dağıtılan **modüler monolit**. Her modülün kendi veritabanı şeması vardır; modüller birbirine yalnız `Contracts` projeleri ve olaylarla bağlanır, sınırları mimari testler korur.

```
src/Host/WebApi          Modülleri birleştiren uygulama: hata yönetimi, SignalR, Hangfire, demo verisi.
src/Modules/
  ProgressPayment        Hakediş. DDD + CQRS: Domain (dış bağımlılığı yok), Application (MediatR),
                         Infrastructure (EF Core, Excel ve PDF raporları), Contracts.
  Projects               Projeler.
  Catalog                Tarihli birim fiyat (poz) listeleri, ölçü kuralları.
  Takeoff                IFC modelinden metraj, poz eşleme, revizyon farkı.
  Tender                 İhale belgelerinin ve teklifin tutarlılık kontrolü.
  Identity               Firmalar, kullanıcılar, roller, oturum.
src/BuildingBlocks       Ortak altyapı: firma filtresi, outbox, doğrulama ve transaction pipeline'ları.
src/SharedKernel         Ortak değer tipleri: PozCode, MeasureUnit.
workers/aec-worker       IFC geometrisi, kalıp alanı ve IDS denetimi (Python, IfcOpenShell, FastAPI).
src/Addins/Revit         Revit eklentisi: Core (.NET 8 ve 10; Revit gerektirmez) ve Plugin (Revit 2027; çözümde değil).
tools/TenderEval         İhale okuyucusunun ölçümü ve örnek ihalenin üretimi.
datasets/                Kendi ürettiğimiz örnek model (iki revizyon) ve örnek ihale.
web/                     React + TypeScript arayüzü (Vite, Mantine, TanStack Query, React Router).
deploy/                  Docker Compose, Caddy, sunucu kurulumu.
```

Kod kuralları: [Structure.md](Structure.md) · Kararlar: [docs/adr](docs/adr/README.md)

Birkaç tasarım kararı:

- **Firma yalıtımı sorguya bırakılmaz.** Her kayıt bir firmaya aittir; EF Core filtresi sorguları süzer, kayıt sırasında firma otomatik yazılır ve başka firmanın kaydını değiştirme girişimi reddedilir.
- **Outbox.** Onay bildirimi, onayla aynı transaction'da kaydedilir ve sonra gönderilir: onay geri alınırsa bildirim çıkmaz, sunucu kapanırsa bildirim kaybolmaz.
- **Tutarlar veritabanında saklanmaz, domain'de hesaplanır.** Hakedişte sadece miktarlar ve oranlar tutulur; API yanıtındaki, Excel'deki ve PDF'teki her rakam aynı hesaplama kuralından gelir.
- **Kümülatif giriş.** Sahada ölçülen şey "bu ay ne kadar döküldü" değil "bugüne kadar toplam ne kadar döküldü"dür. Bu dönem miktarı ondan türetilir; böylece önceki dönemdeki hatalı ölçümler sonraki hakedişte doğal olarak düzeltilir.
- **AutoMapper yok.** Entity → DTO dönüşümleri elle yazıldı. Alan adı değişikliği çalışma anında değil, derleme anında yakalanır.
- **Arayüz hesap yapmaz, sadece önizler.** Miktar girerken tutarlar anlık gösterilir ama kaydedilen her rakam sunucuda domain kuralıyla hesaplanır; iş kuralı ihlalleri sunucunun Türkçe hata mesajıyla gösterilir.
- **Rapor formatları ayrı sınıflar.** Her format bir `IHakedisRaporuOlusturucu` implementasyonu. Yeni format eklemek için tek bir sınıf yazıp DI'a kaydetmek yeterli.

## Teknolojiler

**Backend:** .NET 10 · ASP.NET Core · EF Core 10 · PostgreSQL (Npgsql) · MediatR · FluentValidation · ClosedXML · QuestPDF · ASP.NET Core Identity · SignalR · Hangfire · Serilog · Swagger · xUnit · Testcontainers · NetArchTest · xBIM Essentials · PdfPig

**Frontend:** React 19 · TypeScript · Vite · Mantine · TanStack Query · React Router · That Open Components (three.js, web-ifc)

**IFC servisi:** Python · IfcOpenShell · ifctester · Shapely · FastAPI

## Kurulum

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js 22+](https://nodejs.org/), PostgreSQL 14+.

1. **Veritabanı bağlantısı.** Parola depoda tutulmaz; .NET User Secrets kullanılır:

   ```bash
   cd src/Host/WebApi
   dotnet user-secrets set "ConnectionStrings:DefaultConnection"  "Host=localhost;Port=5432;Database=HakedisTakip;Username=postgres;Password=<parola>"
   dotnet user-secrets set "ConnectionStrings:HangfireConnection" "Host=localhost;Port=5432;Database=HakedisTakipHangfire;Username=postgres;Password=<parola>"
   cd ../../..
   createdb -U postgres HakedisTakipHangfire
   ```

2. **API'yi çalıştır.** Uygulama veritabanını kendisi oluşturur, günceller ve demo firmasını ekler:

   ```bash
   dotnet run --project src/Host/WebApi --launch-profile http
   ```

   Swagger: http://localhost:5229/swagger

3. **Arayüzü çalıştır** (ayrı bir terminalde):

   ```bash
   cd web
   npm install
   npm run dev
   ```

   Uygulama: http://localhost:5173. Giriş ekranında bir demo rolü seçin veya yeni firma hesabı oluşturun.

   Eski bir sürümden kalan demo verisini yenilemek için API'yi bir kez `Demo__ResetOnStartup=true` ortam değişkeniyle başlatın. Yalnız demo firmasının verisi silinip yeniden oluşturulur.

4. **IFC geometri servisi (isteğe bağlı).** Demo modelleri servis olmadan da çalışır. Kendi modelinizin kalıp alanı ve geometri kontrolü için Python 3.11+ ile:

   ```bash
   cd workers/aec-worker
   pip install -r requirements.txt
   python -m uvicorn app:app --port 8010
   ```

   API'yi `AecWorker__Url=http://localhost:8010` ortam değişkeniyle başlatın.

Sunucuya kurulum: [deploy/README.md](deploy/README.md).

## API

| Metot | Uç nokta | Açıklama |
|---|---|---|
| `POST` | `/api/auth/login`, `/logout`, `/register`, `/demo` | Oturum aç / kapat, firma kaydı, demo girişi |
| `GET` | `/api/auth/me` | Oturumdaki kullanıcı, firması ve yetkileri |
| `POST` | `/api/projects` | Proje oluştur |
| `GET` | `/api/projects`, `/api/projects/{id}` | Projeleri listele / getir |
| `GET` | `/api/catalog/prices?date=…&search=…` | Verilen tarihte geçerli birim fiyatlar |
| `GET`, `POST` | `/api/catalog/books` | Fiyat listelerini getir / Excel veya CSV'den yükle |
| `DELETE` | `/api/catalog/books/{id}` | Fiyat listesini sil |
| `POST` | `/api/taseronlar` | Taşeron oluştur |
| `GET` | `/api/taseronlar`, `/api/taseronlar/{id}` | Taşeronları listele / getir |
| `POST` | `/api/sozlesmeler` | Sözleşme oluştur (oranlarla birlikte) |
| `GET` | `/api/sozlesmeler`, `/api/sozlesmeler/{id}` | Sözleşmeleri listele / getir |
| `POST` | `/api/sozlesmeler/{id}/kalemler` | Sözleşmeye kalem ekle |
| `DELETE` | `/api/sozlesmeler/{id}/kalemler/{kalemId}` | Kalem sil |
| `POST` | `/api/sozlesmeler/{id}/aktiflestir` | Sözleşmeyi aktifleştir |
| `POST` | `/api/hakedisler` | Yeni dönem hakedişi aç |
| `GET` | `/api/hakedisler?sozlesmeId=…`, `/api/hakedisler/{id}` | Hakedişleri listele / detay (icmal dahil) |
| `PUT` | `/api/hakedisler/{id}/miktarlar` | Kümülatif miktarları gir |
| `PUT` | `/api/hakedisler/{id}/gecikme-gunu` | Bu dönemin gecikme gününü gir |
| `POST` | `/api/hakedisler/{id}/kesintiler` | Kesinti ekle |
| `DELETE` | `/api/hakedisler/{id}/kesintiler/{kesintiId}` | Kesinti sil |
| `POST` | `/api/hakedisler/{id}/onaya-gonder` | Onaya gönder |
| `POST` | `/api/hakedisler/{id}/onayla` | Onayla (kilitler) |
| `POST` | `/api/hakedisler/{id}/reddet` | Gerekçeyle reddet (taslağa döner) |
| `GET` | `/api/hakedisler/{id}/rapor?format=Excel\|Pdf` | Hakediş raporunu indir |
| `GET` | `/api/odemeler` | Proje bazında ödeme ve teminat raporu |
| `GET` | `/api/hakedisler/{id}/odeme` | Vade, belgeler ve ödemeler |
| `PUT`, `POST` | `/api/hakedisler/{id}/odeme/belgeler`, `…/kayitlar` | Belgeleri kaydet / ödeme ekle |
| `GET` | `/api/hakedisler/{id}/e-fatura` | UBL-TR fatura taslağını indir |
| `GET` | `/api/sozlesmeler/{id}/kapanis` | Kabul tarihleri, teminat bakiyesi ve iadeler |
| `PUT` | `/api/sozlesmeler/{id}/kabul-tarihleri`, `…/odeme-kosullari` | Kapanış adımları / vade ve belge listesi |
| `POST` | `/api/sozlesmeler/{id}/teminat-iadeleri` | Teminat iadesi kaydet |
| `PUT` | `/api/hakedisler/{id}/kalemler/{kalemId}/metraj` | Metraj cetvelini kaydet |
| `POST` | `/api/takeoff/models/{id}/revisions` | IFC revizyonu yükle |
| `GET` | `/api/takeoff/revisions/{id}?priceDate=…`, `…/excel` | Metraj / metraj cetveli |
| `GET` | `/api/takeoff/revisions/{id}/diff?baseId=…&priceDate=…` | İki revizyonun farkı |
| `GET` | `/api/takeoff/revisions/{id}/bcf?baseId=…&priceDate=…` | Tasarımcı için BCF 2.1 dosyası; `baseId` verilirse revizyon farkı |
| `POST` | `/api/takeoff/revisions/{id}/approve` | Metrajı onayla, iş değişikliği taslağı aç |
| `POST` | `/api/tenders/{id}/documents` | İhale belgesi veya fiyatlı teklif yükle |
| `GET` | `/api/tenders/{id}/report`, `…/excel` | Bulgular, şartname bilgileri ve cetvel |
| `GET` | `/api/tenders/{id}/model-comparison?revisionId=…` | Cetvel miktarları ile IFC metrajının farkı |
| `POST` | `/api/tenders/{id}/live-comparison` | Cetveli Revit eklentisinden gelen elemanlarla karşılaştır; kaydetmez |
| `POST` | `/api/tenders/{id}/contract` | Teklifi taslak sözleşmeye aktar |

Tam liste Swagger'dadır.

Tipik akış: proje ve taşeron oluştur → sözleşme oluştur, kalemleri ekle, aktifleştir → hakediş aç → kümülatif miktarları ve kesintileri gir → onaya gönder → onayla → raporu indir → bir sonraki dönemin hakedişini aç → ödemeleri kaydet → geçici kabul, kesin hakediş ve teminat iadesiyle sözleşmeyi kapat.

## Testler

```bash
dotnet test
```

Entegrasyon testleri [Testcontainers](https://testcontainers.com/) ile geçici bir PostgreSQL açar, bunun için Docker çalışıyor olmalıdır. Docker yoksa `TEST_POSTGRES` ortam değişkenine bir PostgreSQL bağlantı metni verin; testler orada kendi veritabanını oluşturup sonunda siler.

- **Mimari testler (6):** modül sınırları, domain'in altyapıdan bağımsızlığı, her aggregate'in bir firmaya ait olması.
- **Revit eklentisi testleri (38):** birim çevrimi, IFC kimliği, kategori eşlemesi, istemcinin hata mesajları.
- **Entegrasyon testleri (58):** firma yalıtımı, rol yetkileri, oturum, davet, outbox, onay zinciri, denetim kaydı, fiyat farkı, IFC yüklemeden iş değişikliği taslağına akış, tekliften sözleşmeye akış, cetvelin modelle karşılaştırılması, demo işinin ihaleden ödemeye bütün zinciri, ilk hakedişten kesin hakediş ve teminat iadesine tek senaryo, e-fatura taslağının UBL 2.1 şemasıyla doğrulanması, demo sıfırlama, eski veritabanından yükseltme.
- **Fiyat dosyası testleri (16):** Türkçe sayı biçimleri, başlıkla sütun bulma, satır numaralı hatalar.

- **Metraj testleri (40):** IFC okuma, Revit dosyasında görülen hatalı miktarlar, poz eşleme önceliği, miktar kaynağı, `ifcdiff` ile fark karşılaştırması, BCF dosyasının düzeni ve kamerası.
- **İhale testleri (43):** örnek ihaledeki hataların tam listesi, teklife tek tek konan hatalar, şartname bilgileri ve alıntıları, cetvel–model farkının sınıflandırılması.
- **IFC servisi testleri (13, Python):** `cd workers/aec-worker && pip install -r requirements-dev.txt && python -m pytest`

75 hakediş domain testi:
- **Davranış testleri:** miktar/tutar hesabı, önceki hakedişten devralma, durum geçişleri, iş kuralı ihlalleri.
- **17 altın senaryo** (`HakedisHesaplayiciAltinTestleri`, beklenen değerler elle hesaplanıp yorumda gösterildi): eşik altı ve üstü özel taşeron, eşik sınırı, belirlenmiş alıcı, iş artışıyla eşiğin aşılması, yıllara yaygın %5 ve raylı sistem %1 stopaj, kuruşlu kamu hakedişi, %20 avans → %30 mahsup ve bakiyenin sıfırlanması, küsuratlı mahsup oranı, gecikme cezası ve tavanı, damga, SGK/vergi borcu, taşeron zinciri, eksi düzeltme hakedişi.
- **Değişmez testleri:** rastgele girdilerle "ödenecek = tahakkuk − Σ kesinti" ve "Σ dönem mahsubu = avans".

## Sıradaki işler

- **BCF dosyasını bir BIM programında açmak:** Revit için ayrı bir BCF eklentisi gerekir.

## Kapsam dışı (şimdilik)

- İhalede taranmış belge (OCR), çizgisiz PDF cetveli, EKAP'tan otomatik indirme, fiyat önerisi
- E-faturanın imzalanması ve gönderilmesi, GİB schematron kontrolü, geç ödeme faizi
- E-posta gönderimi (davet bağlantısı elle iletilir), parola sıfırlama ve e-posta doğrulama
- Modeldeki donatı, tesisat (MEP) pozları, IFC4.3 geometrisi

## Lisans notu

PDF üretimi için kullanılan [QuestPDF](https://www.questpdf.com/license/), bireyler ve yıllık geliri 1 milyon USD'nin altındaki şirketler için ücretsiz Community lisansıyla kullanılmaktadır; daha büyük şirketlerde ticari kullanım ücretli lisans gerektirir.
