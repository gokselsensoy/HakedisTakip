# ADR-008 — Modüler yapının uygulanışı: kimlik, outbox, dağıtım

Tarih: 22.12.2026 · Durum: Kabul · Tamamladığı kararlar: ADR-001, ADR-002, ADR-004

## Bağlam

ADR-001 modülleri ve sınırları, ADR-002 firma yalıtımını belirledi. Faz 2'de bunlar koda dökülürken aşağıdaki seçimler yapıldı.

## Kararlar

1. **Modül boyutu ihtiyaca göre.** `ProgressPayment` zengin bir domain'e sahip olduğu için katmanlı projelerden oluşur (Domain, Application, Infrastructure, Contracts). `Projects`, `Catalog` ve `Identity` tek projedir. `Contracts` projesi yalnız modülü kullanan başka biri varsa açılır.
2. **Şema başına DbContext.** `progress_payment`, `projects`, `catalog`, `identity`. Şemalar arası foreign key yoktur; hakediş modülü projeyi `IProjectDirectory` arayüzüyle sorar.
3. **Oturum: ASP.NET Core Identity çerezi.** Arayüz ve API aynı adresten sunulduğu için JWT'nin getirisi yok, tarayıcıda token saklama riski var. Çerez HttpOnly ve SameSite=Strict'tir. Firma ve rol yalnız bu çerezden okunur, istek gövdesinden veya başlıktan alınmaz.
4. **Yetki adları.** Uç noktalar role değil yetkiye bağlanır (`ManageContracts`, `EditPayments`, `EnterQuantities`, `EditDeductions`, `ApprovePayments`). Rol → yetki eşlemesi tek yerdedir (`Permissions.RolesByPermission`). Varsayılan politika oturum ister; açık adreslerin listesi testle sabitlenmiştir.
5. **Adlandırılmış sorgu filtreleri (EF Core 10).** `Tenant` ve `SoftDelete` ayrı filtrelerdir. Silinmiş kayıtları görmek isteyen sorgu yalnız `SoftDelete` filtresini kapatır, firma yalıtımı açık kalır.
6. **Outbox.** Entegrasyon olayı, onu doğuran değişiklikle aynı transaction'da modülün `OutboxMessages` tablosuna yazılır. Hangfire 15 saniyede bir işler; hata olursa artan aralıklarla en çok 10 kez dener. Teslimat en az bir kezdir, tüketici tekrara dayanıklı olmalıdır.
7. **Tek imaj.** React çıktısı API'nin `wwwroot` klasöründen sunulur.
8. **Demo verisi komutlardan geçer.** Tabloya doğrudan yazılmaz; demo verisi iş kurallarını bozarsa uygulama hata verir.

## Ertelenenler

| Konu | Neden | Ne zaman |
|---|---|---|
| Hakediş kodunun İngilizceye çevrilmesi (ADR-004) | Taşıma ile aynı anda yapılırsa davranışın değişmediği görülemezdi | Ayrı bir adım |
| S3 dosya soyutlaması | Dosya saklayan bir özellik henüz yok | Faz 3, ataşmanlar |
| Değiştirilemez denetim kaydı | Çok aşamalı onayla birlikte tasarlanacak | Faz 3 |
| `Money`, `Quantity`, `TenantId` tipleri | Kullanacak ikinci modül yok; `SharedKernel` şimdilik `PozCode` ve `MeasureUnit` içerir | İhtiyaç olunca |
| İngilizce arayüz, modül bazında feature flag | Tek dil ve tek ürün varken karşılığı yok | Faz 4–5 |

## Sonuçlar

- Sınırlar `ArchitectureTests`, firma yalıtımı `TenantIsolationTests` ile korunur. İkisi de kasıtlı ihlalle denendi: Catalog'a hakediş domain referansı eklenince ve firma filtresi kaldırılınca testler kırıldı.
- Geçiş migration'ı geri alınamaz (`Down` hata verir); dönüş yolu yedektir.
- Yeni firma kaydı, e-posta doğrulaması eklenene kadar üretimde kapalıdır.
