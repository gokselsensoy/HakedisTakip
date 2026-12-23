# ADR-010 — İhale denetçisinin uygulanışı: ilk sürümde LLM yok

Tarih: 23.12.2026 · Durum: Kabul · İlgili: [ADR-005](005-ihale-denetcisi-cikarim-hatti.md)

## Bağlam

ADR-005, LLM'e iki dar iş bırakmıştı: cetvel kalemini şartnameyle bulanık eşleştirmek ve serbest maddeleri sınıflandırmak. Uygulamada:

- İncelenen ihale dosyalarında tarifler poz numarasıyla başlıyor; eşleştirme numara ve kelime benzerliğiyle yapılabildi.
- Aranan 20 bilgi tip şartnameden gelen kalıp cümlelerle yazılıyor.
- LLM kullanmak, firmanın teklif belgelerini dışarıya göndermek, kişisel verileri maskelemek ve bir API anahtarı yönetmek demek.

## Karar

1. **İlk sürümde LLM kullanılmaz.** Bütün okuma ve kontroller sabit kurallarla, uygulamanın kendi sunucusunda yapılır. Belge dışarı çıkmadığı için maskeleme de gerekmez.
2. **Hücre, sayfadaki çizgilerden bulunur.** Her kelime, dört yönünde en yakın çizginin sınırladığı hücreye aittir. Böylece satırı kaymış, birleşik veya sayfa sonunda bölünmüş hücreler doğru okunur. Çizgisiz cetvel PDF'i desteklenmez; Excel istenir.
3. **Bulgular saklanmaz, istendiğinde hesaplanır.** Saklanan yalnız belgeden okunan içeriktir. Fiyat listesi veya kural değişince eski bulgu ekranda kalmaz. 242 kalemlik, 100 sayfayı aşan dosyada hesap geliştirme bilgisayarında yaklaşık 0,45 saniye sürüyor.
4. **Bir ihalede tek teklif vardır.** Yeni yüklenen, eskisinin yerine geçer.
5. **Teklif sözleşmeye olayla geçer** (`TenderPricedIntegrationEvent`, outbox). Hakediş modülü kalemleri kendi kurallarıyla ekler ve olay ikinci kez gelirse yok sayar.
6. **Ölçüm depodadır, belgeler değildir.** `tools/TenderEval/etiketler.json` belgelerin adresini, SHA-256 özetini ve beklenen değerleri tutar.
7. **Model karşılaştırması ihale modülündedir** (23.12.2026 eki). Metraj miktarları `ITakeoffQuantities` arayüzüyle (`Takeoff.Contracts`) okunur; metraj modülü ihaleyi bilmez.

## Sonuçlar

- Serbest yazılmış maddeler "Bulunamadı" kalabilir. Ölçülen kaçaklar: tip dışı ödeme cümlesi, sabit tutarlı gecikme cezası, "fiyat farkı … talebinde bulunamaz".
- Teknik şartname ve mahal listesi yalnız poz numarası geçtiği yerde karşılaştırılır; numarasız metinle eşleştirme yapılmaz.
- Taranmış belge okunmaz, uyarı verilir (OCR yok).
- Kaçaklar kullanımda sorun olursa ADR-005'teki sınırlar içinde LLM eklenebilir: alıntısı belgede bulunmayan sonuç gösterilmez.
