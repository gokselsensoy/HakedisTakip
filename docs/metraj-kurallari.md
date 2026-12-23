# Modelden metraj kuralları

Kod: `src/Modules/Takeoff/Module/Calculation/`. Geometri: `workers/aec-worker/geometry.py`.

> **Uyarı:** Boşluk düşme ve kalıp teması için resmi metin bulunamadı, donatı oranları yalnız örnektir. Bu yüzden ölçü kuralları koda gömülü değildir: "Eşleme ve ölçü kuralları" ekranından değiştirilir ve doğrulanana kadar "doğrulanmamış" yazar.

## Hangi eleman hangi poza girer

Üç katman sırayla denenir; ilk sonuç veren kazanır.

1. **Tip eşlemesi:** kullanıcının bir eleman tipine bağladığı pozlar. Aynı tipteki bütün elemanlara ve sonraki revizyonlara uygulanır. Tip "metraja girmez" de yapılabilir.
2. **Sınıflandırma kodu:** modelde `IfcClassificationReference` ile yazılmış ÇŞB düzeninde poz numarası (başka sınıflandırmalar atlanır).
3. **Genel kurallar:** sınıf, tür, beton sınıfı ve malzeme adına göre. Aynı ölçü için birden çok kural uyarsa en çok koşulu olan kazanır. Kalıp ve donatı kuralları yalnız beton sınıfı bilinen elemana uygulanır.

Hiçbirine uymayan eleman metraja girmez ama kaybolmaz: "Eksik kalemler" listesinde tipine göre görünür.

## Miktar nereden gelir

| Ölçü | Önce | Yoksa | O da yoksa |
|---|---|---|---|
| Hacim | modeldeki `NetVolume` | geometri | `GrossVolume` |
| Duvar yüzeyi | `NetSideArea` | geometri | `GrossSideArea` |
| Plan alanı | `NetArea` | geometri | `GrossArea` |
| Kalıp alanı | geometri | — | — |
| Uzunluk | `Length` | — | — |
| Donatı | hacim × kg/m³ oranı | — | — |

- Hiçbiri yoksa satır yazılmaz ve elemanda uyarı çıkar; miktar uydurulmaz.
- Modele yazılı hacim geometriden belirlenen orandan (varsayılan %2) fazla saparsa uyarı verilir. Hangi değerin doğru olduğuna program karar vermez; modeldeki değer kullanılır.
- Fark on kattan büyükse bu ölçü farkı değil birim hatasıdır (ör. mm³ sayısı m³ birimiyle yazılmış); geometri kullanılır ve uyarı verilir.
- Modeldeki net alan brüt alandan büyükse kullanılmaz ve uyarı verilir.
- Birden çok malzemesi olan elemanın hacmi bütün katmanları içerir; uyarı verilir. Yalnız beton ödenecekse tip eşlemesinde çarpan girilir (25 cm beton / 55 cm toplam = 0,4545).
- Yüzeyi kapalı olmayan elemanın geometrik hacmi hesaplanmaz.
- Pozun birimi seçilen ölçüyle uyuşmazsa satır alınmaz (ton ↔ kg çevrilir).

## Ölçü kuralları (değiştirilebilir)

| Kural | Varsayılan |
|---|---|
| Duvarda düşülmeyecek en büyük boşluk | 0 m² (bütün boşluklar düşülür) |
| Kalıpta temas eden yüzler | düşülür |
| Donatı oranı (kg/m³): temel / kolon / kiriş / döşeme / perde / diğer | 80 / 140 / 130 / 90 / 100 / 100 |

**Kalıp alanı** = yan ve alt yüzler. Üst yüzler ve temelin zemine oturan altı sayılmaz. Başka bir betonarme elemana değen yüzey düşülür (2 mm'ye kadar aralık temas sayılır).

## Yuvarlama

Miktar **eleman bazında** 3 haneye yuvarlanır, poz toplamı yuvarlanmış satırların toplamıdır; cetvel elle toplanınca aynı sonuç çıkar. Tutar = poz miktarı × birim fiyat, kuruşa yuvarlanır. Eleman bazındaki tutar farkları ayrı ayrı yuvarlandığından toplamları poz tablosundan kuruş farkıyla ayrılabilir.

## Revizyon farkı

- İki revizyon da **bugünkü** kurallarla ve **seçilen tarihin** fiyatlarıyla hesaplanır; fark yalnız tasarımdan gelir.
- Elemanlar GlobalId ile eşleşir. GlobalId'si değişmiş olabilecek çiftler (aynı sınıf ve kat, kutuları en az %50 örtüşen) kullanıcıya sorulur. Karar verilene kadar silinen + eklenen sayılırlar.
- **Komşudan etkilendi:** elemanın kendisi aynıdır, yanındaki değiştiği için kalıp alanı farklıdır.
- Onaylanan revizyonun metrajı o anki haliyle saklanır; kurallar sonradan değişse de değişmez.
- Onay, sözleşmede bir **iş değişikliği taslağı** açar. Sözleşmedeki pozlar sözleşme fiyatıyla, yeni pozlar liste fiyatıyla gelir. Sözleşmede olmayan bir pozun azalması taslağa alınmaz, gerekçede adıyla yazılır.
- Hakedişte "Modelden al", onaylı metrajı kat kat sunar. Önceki hakedişlerde modelden alınmış elemanın yalnız kalan miktarı önerilir.

## Kapsam dışı

Modeldeki donatı, tesisat (MEP) pozları, IFC4.3 geometrisi, BCF. Bir Revit 2021 dosyasıyla denendi (README, "Gerçek bir Revit dosyasıyla deneme"); ArchiCAD dosyasıyla denenmedi.
