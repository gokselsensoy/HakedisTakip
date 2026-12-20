# Spike B — Birim fiyat teklif cetvelini (KİK015.5/Y) PDF'ten okumak

Tarih: 20.12.2026 · Kod: `spikes/B-cetvel-ayristirma/`

## Soru

İhale denetçisinin temeli olan birim fiyat teklif cetveli, LLM kullanmadan, .NET içinde güvenilir şekilde satır satır okunabilir mi?

## Örnek dosya

Kamuya açık bir yapım (mekanik tesisat) ihalesinin cetveli: Doğuş Üniversitesi, İKN 2023/0015, 3 sayfa, dijital PDF (metin katmanı var). Dosya repoya konmadı; kaynak:
`https://www.dogus.edu.tr/docs/default-source/İhale-İlanları/havalandirma-mekanik-tesiat-isleri-ihalesi/birim-fiyat-teklif-cetveli.pdf`

Dosyanın gerçek dünya zorlukları:
- "İş Kalemi No" (poz no) sütunu **yok**; yalnız Sıra No var. Bu dosyada poz bazlı eşleştirme ad üzerinden yapılmak zorunda.
- Çok satırlı kalem adları; bazı miktarlar satır arasında bölünmüş (`102,0` + `3`).
- Dipnot üst simgeleri kelimelere yapışık (`CETVELİ1`, `Açıklaması 6`).
- Başlık hizası veriyle uyuşmuyor ("Birimi" başlığının altında miktar duruyor).
- 2. sayfa başlıksız devam sayfası; 3. sayfa yeni KISIM ve sıra 1'den başlıyor.
- Yüzde ile ifade edilen kalemler (`%45` — boru montaj malzeme bedeli).

## Sonuçlar

| Yöntem | Kalem | Ad doğru | Miktar sayı olarak okundu | Not |
|---|---|---|---|---|
| 1. Tabula (PdfPig portu), çizgili tablo çıkarımı | 37 bulundu | ~%30 | **6 / 37** | Hücreler bölünüyor, sütunlar kayıyor |
| 2. PdfPig kelime koordinatları + kurallar | **37 / 37** | **37 / 37** | **35 / 37** | Kalan 2'si gerçek yüzde kalemleri (`%45`, `%35`) |

Yöntem 2'nin kuralları (`Koordinat.cs`):
1. Sütun sınırları başlık kelimelerinden ("Sıra/No", "Birimi", "Miktarı", "Teklif"); başlıksız sayfa önceki sayfanınkini kullanır.
2. Yeni kalem yalnız **beklenen sıradaki** numarayla başlar (önceki + 1, yeni KISIM'da 1). Ad içindeki "3 kW", "Ø 315" gibi sayılar böylece kalem sanılmıyor.
3. Satır bandı kelime merkezine göre; kelimeler satırlara kümelenip soldan sağa birleştiriliyor.
4. Birim/miktar ayrımı içerikten (sayı → miktar), başlık hizasından değil.
5. Gövde `TOPLAM` satırında (yoksa ilk dipnotta) bitiyor.

## Karar → ADR-005 (ihale denetçisi çıkarım hattı)

- Cetvel **deterministik** okunur (PdfPig, Apache-2.0). LLM cetvel okumada kullanılmaz; kullanılırsa yalnız ad eşleştirmesinde.
- Her satır kaynağına bağlanır: sayfa no + sıra no + ham metin; denetçi bulguları bu referansı gösterir.
- Yüzde kalemleri ayrı bir satır türü (`YuzdeKalemi`) olarak modellenir, aritmetik kontrolde özel işlenir.
- Tabula'nın çizgili tablo modu bu tür cetvellerde kullanılmaz.
- Açık risk: tek örnek dosya. Faz 5'te en az 10 farklı idareden cetvelle (taranmış PDF dahil) tekrar ölçülecek; taranmış dosyalar için OCR ayrı değerlendirilecek.
