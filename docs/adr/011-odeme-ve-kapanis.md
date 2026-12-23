# ADR-011 — Ödeme takibi, sözleşme kapanışı ve e-fatura taslağı

Tarih: 23.12.2026 · Durum: Kabul · İlgili: [ADR-007](007-para-yuvarlama.md), [hesap kuralları 11–14](../hesap-kurallari.md)

## Bağlam

Onaylanan hakedişten sonra üç iş kalıyordu: ödemenin belgeleri ve vadesiyle izlenmesi, sözleşmenin kesin hakedişle kapanması, kesilen teminatın iadesi. Kurallar kamu ve özel sözleşmede farklıdır, özel sözleşmede de büyük ölçüde pazarlığa bağlıdır.

## Karar

1. **Teminat defteri saklanmaz, hesaplanır.** Kesilen tutar onaylı hakedişlerden, serbest kalan kısım kabul tarihlerinden çıkar. Yalnız yapılan iadeler kaydedilir. `TeminatDefteri` ve `OdemeVadesi` yan etkisiz fonksiyonlardır.
2. **Kesin hakediş ayrı bir belge türü değil, `Kesin` işaretli son hakediştir.** Aynı hesap motoru çalışır; farkı kalan avansın tamamını mahsup etmesi ve kesin kabul yapılmışsa teminat kesmemesidir. Kesin hakediş açılınca yeni hakediş açılamaz, onaya gönderilince iş değişikliği onaylanamaz.
3. **Ödeme kilidi sunucudadır.** Aranan belgelerden biri eksik veya süresi dolmuşsa ödeme kaydedilmez. Liste sözleşmede değiştirilebilir.
4. **Uygulama para göndermez**, yapılan ödemeyi ve iadeyi kaydeder. Bunun için ayrı yetki vardır (`RecordPayments`: yönetici, proje müdürü, finans).
5. **Geriye dönük tutarsızlık reddedilir.** Yapılmış bir iadenin veya açılmış kesin hakedişin dayandığı kabul tarihi silinemez.
6. **E-fatura yalnız taslaktır.** UBL-TR XML üretilir ve indirilir; imza, entegratör ve GİB gönderimi yoktur. Belge numarası `TSL` ile başlar, notunda taslak olduğu yazar.
7. **Vade uyarısı** her sabah 08.00'de firma grubuna SignalR ile gider; arayüzde menüdeki sayı ve Ödemeler sayfası gösterir. E-posta gönderilmez.

## Sonuçlar

- E-fatura testi **OASIS UBL 2.1 XSD** şemasıyla yapılır. GİB'in schematron iş kuralları çalıştırılmadı; bu nedenle "GİB'den geçer" denemez.
- Web arayüzü SignalR'a bağlanmaz; açık sayfada gecikme bir sonraki yenilemede görünür.
- Kesin teminat mektubu, gecikme faizi, kısmi kabul ve teminatın banka mektubuyla değiştirilmesi izlenmez.
