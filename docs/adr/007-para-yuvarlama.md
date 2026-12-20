# ADR-007 — Para yuvarlama kuralı

Tarih: 20.12.2026 · Durum: Kabul

## Bağlam

Hakedişte kuruşun nasıl yuvarlanacağını belirleyen resmi bir düzenleme bulamadık (araştırma notları: `research_notes/`). Kuralı açıkça seçmezsek aynı hakediş ekranda, Excel'de ve PDF'te farklı kuruşlar gösterebilir. Dönem tutarlarının toplamı da kümülatif tutardan sapabilir. Avans mahsubu ve gecikme cezası birkaç hakedişe yayıldığı için bu sapma büyüyebilir.

## Karar

1. **Tek yuvarlama fonksiyonu:** `ParaHesabi.Yuvarla` = 2 hane (kuruş), `MidpointRounding.AwayFromZero` (0,005 → 0,01; −0,005 → −0,01). Banker's rounding kullanılmaz, çünkü elle hesap yapan kullanıcının beklentisi "yarım yukarı".
2. **Kalem bazında:** kalemin önceki ve kümülatif tutarları ayrı ayrı yuvarlanır. Dönem tutarı = yuvarlanmış kümülatif − yuvarlanmış önceki. Bu yüzden dönemlerin toplamı her zaman kümülatife eşittir.
3. **Her icmal tutarı ayrı yuvarlanır:** KDV, tevkifat, stopaj, damga, teminat, mahsup ve ceza kendi matrahından hesaplanıp kuruşa yuvarlanır. Tevkifatın matrahı yuvarlanmış KDV'dir.
4. **Toplamlar yeniden yuvarlanmaz:** tahakkuk, kesintiler toplamı ve ödenecek tutar, yuvarlanmış satırların toplamı ya da farkıdır. İcmaldeki her satır kâğıt üzerinde toplanınca sonuç tutar.
5. **Yayılan tutarlar kümülatif fark yöntemiyle hesaplanır:** avans mahsubu ve gecikme cezasında önce kümülatif değer hesaplanır (tavanla sınırlanır, yuvarlanır), dönem değeri iki kümülatif değerin farkıdır. Toplam mahsup kuruşu kuruşuna avans tutarına, toplam ceza tavana eşit olur.
6. **Eşik karşılaştırması yuvarlanmış tutarla yapılır:** KDV dahil sözleşme bedeli kuruşa yuvarlandıktan sonra tevkifat eşiğiyle karşılaştırılır.

## Doğrulama

- `HakedisHesaplayiciAltinTestleri`: G03 (eşik sınırı), G08 (her kesinti ayrı yuvarlanır), G10 (küsuratlı mahsup oranı).
- Değişmez testleri: 500 rastgele girdide "ödenecek = tahakkuk − Σ kesinti", her satır en fazla 2 hane. 200 rastgele iş programında "Σ dönem mahsubu = avans".
- `HakedisTests.DonemTutarlariToplami_KurusYuvarlamasiylaBirlikte_KumulatifTutaraEsittir`.

## Sonuçlar

- Bir idare veya mali müşavir farklı bir kural isterse (ör. yalnız toplamda yuvarlama) bu ADR'nin yerini alan yeni bir ADR yazılır, kural `HesapProfili`'ne parametre olarak eklenir.
- e-Fatura (UBL-TR) satır yuvarlaması Faz 6'da bu kuralla karşılaştırılacak.
