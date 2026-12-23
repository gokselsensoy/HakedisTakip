# Hakediş hesap kuralları

Bu belge, hesap motorunun (`src/Modules/ProgressPayment/Domain/Hesaplama/HakedisHesaplayici.cs`) uyguladığı her kuralı, formülünü, kaynağını ve doğrulama durumunu listeler.

> **Uyarı:** Kurallar ağırlıkla ikincil kaynaklara (meslek siteleri, mali müşavir yazıları) dayanır. Proje bir portföy çalışmasıdır; mali müşavir (SMMM/YMM) kontrolü yapılmadı. Gerçek bir hakedişte kullanmadan önce kuralları mali müşavirinize teyit ettirin.

Doğrulama durumları:
- **İkincil:** en az bir meslek kaynağıyla uyumlu, birincil metin (kanun, tebliğ, KİK kararı) okunmadı.
- **Açık:** kaynaklar arasında fark var ya da teyit gerekiyor.

## Yapılandırma

Kod içinde sabit oran yok. Her oran sözleşmenin `HesapProfili`'nde saklanır ve hakediş açılırken hakedişe kopyalanır. Mevzuat değişirse eski hakedişler değişmez. Formdaki öneri değerleri `src/Modules/ProgressPayment/Domain/Common/MevzuatVarsayilanlari.cs` dosyasındadır.

| Alan | Özel taşeron (öneri) | Kamu (öneri) |
|---|---|---|
| Alıcı türü | Diğer KDV mükellefi (eşikli) | Belirlenmiş alıcı |
| KDV / tevkifat / kod | %20 / 4/10 / 601 | %20 / 4/10 / 601 |
| Tevkifat eşiği (KDV dahil) | 5.000.000 TL | (uygulanmaz) |
| Stopaj | 0 (yıllara yaygınsa %5) | %5 (raylı sistem vb. %1) |
| Damga vergisi | 0 (opsiyonel) | binde 9,48 |
| Teminat | %5 | %3 |
| Avans mahsup katsayısı | 1,5 | 1,5 |
| Günlük gecikme cezası / tavan | sözleşmeye göre / 0 | sözleşmeye göre / %15 |

## Hesap sırası

```
C  = kümülatif iş tutarı − önceki iş tutarı            (KDV hariç)
F  = fiyat farkı                                       (yoksa 0, eksi olabilir)
D  = (C + F) × KDV oranı
E  = C + F + D                                           (tahakkuk)
K  = stopaj + damga + tevkifat + SGK borcu + vergi borcu
     + avans mahsubu + gecikme cezası + teminat + diğer elle kesintiler
N  = E − K                                             (ödenecek)
```

Satır sırası kamu hakediş raporu düzenini izler ([hakedis.org](https://www.hakedis.org/yapim-islerinde-hakedis-kesintileri-ve-yuklenicilerin-diger-mali-yukumlulukleri/)). Yuvarlama: [ADR-007](adr/007-para-yuvarlama.md).

## Kurallar

### 1. KDV tevkifatı — İkincil (eşik: Açık)
- Belirlenmiş alıcıda (kamu idareleri vb.) tutardan bağımsız 4/10.
- Diğer KDV mükelleflerinde yalnız **KDV dahil sözleşme bedeli ≥ 5.000.000 TL** ise. İş artışı ya da fiyat farkıyla eşik sonradan aşılırsa, aşıldığı hakedişten itibaren uygulanır. Güncel bedel = ilk bedel + onaylı iş değişiklikleri + ödenen fiyat farkları.
- Tevkif edilen KDV ile yükleniciye ödenen KDV ayrı gösterilir. e-Fatura kodu 601 saklanır.
- Taşeron zincirinde her halka kendi sözleşmesine göre karar verir.
- Kaynaklar: [Andersen](https://tr.andersen.com/tr/images/pdf/2021-30-kdv-tevk%C4%B1fat-uygulamas%C4%B1-deg%C4%B1s%C4%B1kl%C4%B1kler%C4%B1.pdf), [Orka](https://orka.com.tr/tevkifat-siniri-nedir-2026-tevkifat-siniri-kac-tl/), [muhasebetr](https://www.muhasebetr.com/mobil/sorucevap/haber_oku.php?haber_id=4349).
- **Açık:** eşiğin "≥" mi ">" mi olduğu ve sınırın güncel tutarı KDV Genel Uygulama Tebliği'nden teyit edilmedi. Motor "≥" uygular (test G03).
- Testler: G01–G05, G15, G17.

### 2. Gelir/kurumlar vergisi stopajı — İkincil
- Yıllara yaygın inşaat ve onarım işlerinde hakediş (KDV hariç) × %5. Raylı sistem, gemi ve nükleer santral işlerinde %1. Yer teslimi ve geçici kabul aynı takvim yılındaysa 0.
- Alt yüklenici hakedişlerine de uygulanır.
- Eksi (düzeltme) hakedişte stopaj kesilmez. İadesi muhasebe konusu, kapsam dışı.
- Kaynaklar: [vergimerkezi](https://vergimerkezi.com.tr/stopaj-oranlari-tablosu), [hakedis.org](https://www.hakedis.org/yapim-islerinde-hakedis-kesintileri-ve-yuklenicilerin-diger-mali-yukumlulukleri/), [alomaliye](https://www.alomaliye.com/2025/06/02/yillara-sari-insaat-isinde-alt-yuklenicilere-yapilacak-hakedis-odemelerinde-tevkifat/).
- Testler: G06, G07, G15, G16.

### 3. Teminat kesintisi — İkincil
- Kamu: kesin teminat (%6) sözleşmede ayrıca verilir. Ara hakedişlerden %3 kesilir. Fiyat farkının %6'sı ayrı satırda kesilir (oran sözleşmede değiştirilebilir).
- Özel: sözleşmedeki retention oranı (genelde %5–10).
- Düzeltme hakedişinde (C < 0) teminat eksi çıkar, yani iade edilir. İade kuralları: kural 11.
- Kaynaklar: [hakedis.org teminat](https://www.hakedis.org/yapim-islerinde-teminat-ve-teminat-iadeleri/), [Konstra](https://www.konstraerp.com/blog/taseron-hakedisi-nasil-hazirlanir).
- Testler: G07, G08, G16.

### 4. Avans mahsubu — İkincil
- Mahsup oranı = (avans / ilk sözleşme bedeli) × 1,5. Örnek: %20 avans → %30 mahsup.
- Kümülatif mahsup = min(kümülatif iş × mahsup oranı, avans). Dönem mahsubu iki kümülatif değerin farkıdır. Kalan bakiye icmalde gösterilir; avans bitince mahsup durur.
- Avans tanımlı sözleşmede elle "avans mahsubu" kesintisi eklenemez (`AVANS_MAHSUBU_OTOMATIK`).
- Kaynak: [hakedis.org](https://www.hakedis.org/yapim-islerinde-hakedis-kesintileri-ve-yuklenicilerin-diger-mali-yukumlulukleri/).
- Testler: G09, G10, değişmez testi.

### 5. Gecikme cezası — İkincil (oran: sözleşmeye özgü)
- Ceza = günlük oran × gecikme günü × **ilk sözleşme bedeli**. Toplam ceza, tavan oranı tanımlıysa ilk bedel × tavanı aşamaz (örnek sözleşmede %15).
- Gecikme günü her hakedişte girilir; önceki hakedişlerin günleri `OncekiGecikmeGunu` olarak taşınır. Ceza kümülatif fark yöntemiyle hesaplanır.
- Günlük oranın varsayılanı yok, sözleşmeden girilir. Kaynak notlarımızda "binde 3–6" ifadesi geçiyor; bunun "on binde" mi "binde" mi olduğu teyit edilmedi.
- Kısmi gecikmede yalnız ilgili kısmın bedelini esas alma kapsam dışı.
- Kaynaklar: [hakedis.org](https://www.hakedis.org/yapim-islerinde-hakedis-kesintileri-ve-yuklenicilerin-diger-mali-yukumlulukleri/), [örnek idari şartname](https://e-madencilik.com/images/ihale/2138_idari_sartname.pdf).
- Testler: G11, G12.

### 6. Damga vergisi — İkincil (özel sektör: Açık)
- Kamu hakedişinde KDV hariç hakediş tutarı × binde 9,48. Eksi hakedişte kesilmez.
- Özel taşeron hakedişinde uygulanıp uygulanmadığını doğrulayamadık, bu yüzden opsiyonel (varsayılan kapalı).
- Kaynak: [hakedis.org](https://www.hakedis.org/yapim-islerinde-hakedis-kesintileri-ve-yuklenicilerin-diger-mali-yukumlulukleri/).
- Testler: G07, G08, G13.

### 7. SGK ve vergi borcu mahsubu — İkincil
- Ayrı kesinti türleri (`SgkBorcuMahsubu`, `VergiBorcuMahsubu`); icmalde ayrı satırlarda görünür. Tutar idarenin borç sorgusundan gelir, elle girilir.
- Kamu modunda icmal ödeme öncesi sorgu uyarısı gösterir. Sınırlar: SGK 50.000 TL (15.11.2026 sonrası ilanlar), vergi 5.000 TL.
- Özel sektörde müteselsil sorumluluğa karşı tutulan güvence de SGK türüyle girilebilir.
- Kaynaklar: [muhasebetr 2026/23](https://www.muhasebetr.com/mobil/mevzuat/mevzuat_oku.php?mevzuat_id=7261), [hukukcularevi vergi](https://hukukcularevi.com/vergi-borcu-yuzunden-hakedis-kesildi-borcu-yoktur-yazisi-5000-tl-siniri-temlik-tecil-yuzde-10-dava-muvafakat-6183-22a/), [hukukcularevi SGK](https://hukukcularevi.com/taseronun-alt-isverenin-sgk-borcu-asil-isveren-idare-sorumlulugu-anahtar-teslim-idari-para-cezasi-hakedis-kesintisi-odeme-emri-taserona-rucu-5510-12-88-90-4735-15/).
- Test: G14.

### 8. Fiyat farkı (kamu yapım işi) — Birincil metin okundu
Kaynak: 4734 sayılı Kanuna Göre İhalesi Yapılan Yapım İşlerinde Uygulanacak Fiyat Farkına İlişkin Esaslar (2013/5217, 32971 sayılı Resmî Gazete'deki değişiklik işlenmiş hali). Kod: `FiyatFarkiHesaplayici.cs`.

```
F  = An × B × (Pn − 1)                 B = 0,90
Pn = Σ ağırlık × (güncel endeks / temel endeks)
```

- Ağırlıkların toplamı 1'dir. Girdi grupları: işçilik, metalik olmayan mineral, demir-çelik, akaryakıt, diğer yakıt, ağaç, diğer malzeme, makine.
- Mahsup edilen avans An'dan düşülür; Pn < 1 ise düşülmez (md. 6/6).
- İş programının gerisinde kalan işte, programdaki ay ile yapıldığı ayın Pn'inden **düşük** olanı kullanılır (md. 7/2). Yapılan iş önce en eski eksik ayı kapatır. İlerideki iş yapıldığı ayla hesaplanır (md. 7/5).
- Endeks henüz yayımlanmadıysa fark hesaplanmaz; hakediş farksız onaylanabilir, fark sonraki hakedişe eklenir. Tutar hiçbir zaman tahmin edilmez.
- Esaslar'da yuvarlama kuralı yok. Bizim seçimimiz: Pn altı hane, tutar kuruş.
- Endeksler elle ya da Excel/CSV ile yüklenir. Demodaki endeksler temsilidir (`TEMSILI-…`).
- **Açık:** stopaj ve damga vergisi matrahına fiyat farkı dahil edildi (C + F). Kaynaklarda açık bir ifade bulunamadı.
- Testler: `FiyatFarkiTestleri`.

### 9. İş artışı ve eksilişi — İkincil
- Sözleşme bedeli yalnız **onaylanmış** iş değişikliğiyle değişir. Sözleşmedeki pozun fiyatı aynı kalır, yeni pozun fiyatı değişiklikte belirlenir.
- Onaylı değişikliklerin net toplamı ilk bedelin belirlenen oranını aşamaz (kamuda birim fiyatlı işte varsayılan %20, özelde sınır yok).
- Bir poz, hakedişlerde yapılmış miktarın altına indirilemez.
- Avans mahsubu ve gecikme cezası **ilk** bedele, tevkifat eşiği **güncel** bedele göre hesaplanır.
- Testler: `Faz3DomainTestleri`.

### 10. Onay ve kanıt
- Onay aşamaları sözleşmede seçilir (saha → teknik ofis → proje müdürü → finans). Reddedilen hakediş taslağa döner ve onay baştan başlar.
- Hakediş onaya gönderildikten sonra miktar, metraj ve ek dosya değişmez.
- Hakediş modülündeki her işlem denetim kaydına yazılır. Kayıtlar birbirine özetle (hash) bağlıdır ve veritabanında değiştirilemez.
- Metraj satırı = adet × en × boy × yükseklik, 3 haneye yuvarlanır; minha satırı düşülür. Cetveli olan kalemin bu dönem miktarı cetvelden gelir.

### 11. Kesin hakediş ve teminat iadesi — İkincil
- **Kesin hakediş** sözleşmenin son hakedişidir. Kalan avansın tamamı mahsup edilir. Kesin kabul yapılmışsa teminat kesilmez; yapılmamışsa kesilir ve kesin kabulde iade edilir. Fiyat farkı kesinleşmemiş dönem varken onaya gönderilemez.
- Açılma koşulu: kamuda kesin hesap onayı **ve** kesin kabul (YİGŞ md. 40), özelde geçici kabul (bizim seçimimiz; sözleşmeye göre değişir).

| Teminat | Geçici kabulde | Sonra |
|---|---|---|
| Özel, hakedişten kesilen | sözleşmedeki oran (öneri %50) | kalanı kesin kabulde |
| Kamu, hakedişten kesilen | — | tamamı kesin hesap onayında (birim fiyatlı iş) |
| Kamu, fiyat farkından kesilen | sözleşmedeki oran (öneri %50) | kalanı kesin kabulde; ikisi için de SGK ilişiksizlik belgesi gerekir |

- Kaynaklar: 4735 sayılı Kanun md. 13, Yapım İşleri Genel Şartnamesi md. 40 ve 45, [hakedis.org teminat](https://www.hakedis.org/yapim-islerinde-teminat-ve-teminat-iadeleri/). Madde metinleri meslek sitesindeki aktarımından okundu.
- **Açık:** hakedişten kesilen teminatın oranı için kaynaklar farklıdır: biri Pn güncellemesi yoksa %5, varsa %3 der. Oran sözleşmede girilir. Götürü bedelli kamu işinde bu kesinti geçici kabulde iade edilir; uygulama birim fiyatlı işi esas alır.
- Testler: `KapanisTestleri`, `OdemeKapanisTests`.

### 12. Ödeme vadesi — Özel: birincil metin okundu · Kamu: İkincil
- **Özel:** faturadan sonra sözleşmedeki gün (öneri 30). Fatura onaydan önce kesildiyse süre onaydan başlar. Fatura yoksa vade işlemez.
- TTK md. 1530: süre kararlaştırılmamışsa 30 gün. Kararlaştırılan süre en çok 60 gündür; daha uzunu açıkça kararlaştırılmalı ve ağır haksızlık yaratmamalıdır. Alacaklı KOBİ ya da borçlu büyük işletmeyse 60 gün aşılamaz. Uygulama 60 günü aşan süreyi engellemez, uyarır.
- **Kamu:** tahakkuktan sonra 15 gün. Tahakkuk girilmediyse onaydan sonra 30 + 15 gün. Kaynak: 30.07.2025 tarihli ve 32971 sayılı Resmî Gazete değişikliği (1.9.2025 sonrası ihaleler), hakedis.org aktarımı.
- Resmî tatile denk gelen vade kaydırılmaz. Geç ödeme faizi hesaplanmaz.

### 13. Ödeme öncesi belgeler — İkincil
- Öneri — özel: fatura, SGK hizmet bildirgesi, ücret bordrosu ve dekontu. Kamu: fatura, SGK ve vergi borcu yoktur yazıları. Liste sözleşmede değiştirilir.
- Vergi borcu yoktur yazısı belge tarihinden sonra 15 gün geçerli sayılır. Diğer belgelerde süre aranmaz.
- Belge eksikse ödeme kaydedilmez. Ödemelerin toplamı "ödenecek" tutarı aşamaz.

### 14. E-fatura taslağı (UBL-TR) — Birincil kılavuzlar okundu
- Kaynak: GİB UBL-TR Fatura, Ortak Elemanlar ve Kod Listeleri (v1.43) kılavuzları.
- Matrah = bu dönem iş + fiyat farkı. Tevkifat varsa tür `TEVKIFAT`, kod sözleşmedeki (601), ödenecek = matrah + KDV − tevkif edilen KDV. Stopaj, teminat, avans ve mahsuplar faturada gösterilmez.
- Şahıs taşeronda (TCKN) unvanın son kelimesi soyadı sayılır.
- **Açık:** çıktı OASIS UBL 2.1 XSD şemasından geçer; GİB'in schematron kuralları çalıştırılmadı.

Modelden (IFC) gelen metrajın kuralları: [metraj-kurallari.md](metraj-kurallari.md).

## Bilinçli olarak kapsam dışı

| Konu | Ne zaman |
|---|---|
| Kesin teminat mektubunun takibi, geç ödeme faizi hesabı, kısmi kabul | Kapsam dışı |
| E-faturanın imzalanması ve gönderilmesi | Kapsam dışı |
| 4/10 dışındaki tevkifat oranları ve kodları | Kapsam dışı |
