# ADR-005 — İhale denetçisi: deterministik çıkarım, sınırlı LLM

Tarih: 20.12.2026 · Durum: Kabul · Dayanak: `docs/discovery/03-spike-b-cetvel-ayristirma.md`

## Bağlam

Denetçinin değeri, yanlış alarm ve uydurma (halüsinasyon) üretmemesine bağlı. Kamu ihalesinde aritmetik hatalı teklif düzeltilmeden elenir; bu yüzden kontrolün kendisi hatasız olmalı. Spike B'de birim fiyat teklif cetvelinin (KİK015.5/Y) kurallı koordinat yöntemiyle 37/37 kalem doğru okunduğu, Tabula'nın çizgili tablo modunun ise yalnız 6/37 miktarı okuyabildiği ölçüldü.

## Karar

1. **Cetvel okuma deterministik:** PdfPig (Apache-2.0) kelime koordinatları + kurallar. LLM cetvel okumada kullanılmaz.
2. **Aritmetik ve tutarlılık kontrolleri deterministik:** miktar × birim fiyat, toplamlar, birim uyumu, sıra sürekliliği, yüzde kalemleri.
3. **İdari alan çıkarımı (ceza, avans, fiyat farkı, süre…) madde başlığına çapalı:** madde numarası yalnız ipucu, çünkü sürüme göre kayıyor (fiyat farkı 45.3.1 veya 46).
4. **LLM yalnız iki yerde:** (a) cetvel kalemi ↔ teknik şartname / mahal listesi bulanık eşleştirmesi, (b) serbest metinli maddelerin sınıflandırılması.
5. **Her bulgu kanıtlı:** sayfa no + birebir alıntı. LLM'in döndürdüğü alıntı, sayfa metninde programla aranır (tr-TR normalizasyonu); bulunamayan alıntı bulgu olarak gösterilmez.
6. **Araç karar vermez:** çıktı uyarı listesidir; teklif taslağı, fiyat önerisi, gir/girme kararı kapsam dışı.
7. **Ölçüm:** elle etiketlenmiş test seti üzerinde precision/recall; yalnız kural, yalnız LLM ve hibrit karşılaştırması.

## Sonuçlar

- Açık repoda EKAP dosyası tutulmaz; yalnız kaynak URL'si, SHA-256 özeti ve etiketler.
- Taranmış PDF'ler için OCR ayrı değerlendirilecek (Faz 5).
- Yüzde kalemleri (`%45` gibi) ayrı satır türü olarak modellenir.
