# ADR-009 — Modelden metrajın uygulanışı

Tarih: 23.12.2026 · Durum: Kabul · Dayanak: ADR-003, ADR-006, ADR-008

## Bağlam

ADR-003 iki parçalı okumayı (xBIM + `aec-worker`), ADR-006 eleman eşlemesini belirledi. Uygulamada açık kalan konular: okuma nerede çalışacak, geometri servisi yoksa ne olacak, onaylanan metraj hakedişe nasıl geçecek.

## Karar

- **Yeni modül `Takeoff`**, kendi şemasıyla. Poz fiyatını ve ölçü kurallarını `Catalog.Contracts`, projeyi `Projects.Contracts` üzerinden okur.
- **Okuma sırası veritabanındadır, Hangfire'da değil** (ADR-003'ten sapma). Satır `FOR UPDATE SKIP LOCKED` ile alınır; yükleme anında başlar, program kapanırsa iş süresi dolunca yeniden alınır, üç denemeden sonra bırakılır. Modeller tek tek okunur çünkü bellek ister.
- **Geometri isteğe bağlıdır.** Servis kapalıysa revizyon modeldeki miktarlarla kullanılabilir; kalıp alanı ve çapraz kontrol eksik kalır ve ekranda bu yazar.
- **Hakedişe geçiş olayla:** onay `TakeoffRevisionApprovedIntegrationEvent` yayımlar (outbox). `ProgressPayment` bundan bir iş değişikliği **taslağı** açar; sözleşmeyi kendiliğinden değiştirmez.
- **Metraj satırları hakedişe kendiliğinden yazılmaz,** kullanıcı "Modelden al" ile çeker. Hangi katın bu dönem yapıldığını model bilmez.
- **Onaylanan metraj kopyalanır.** Sonradan değişen kural veya fiyat, onaylanmış revizyonu etkilemez.
- **3B görüntüleyici** kütüphanesi (~5 MB) yalnız açılınca yüklenir. IFC çözümleyicisinin wasm dosyası sabit bir yoldan sunulur (`web/vite.config.ts`).
- **Demo servis istemez:** iki örnek modelin geometri sonucu depoda kayıtlıdır (`DemoGeometry`). CI'daki worker testleri gerçek hesabı ayrıca dener.

## Sonuçlar

- Dosyalar diskte durur (`FileStorage:Path`), yedeklemeye dahildir. Birden çok sunucuda S3 uyumlu bir uygulama gerekir.
- Fark sonucu, `ifcdiff` ile eleman kümesi düzeyinde karşılaştırılır. `ifcdiff`'in özellik karşılaştırması kullanılmaz: dosya içi satır numaralarını da karşılaştırdığı için değişmeyen elemanları değişmiş gösteriyor.
- Süre eleman sayısıyla doğru orantılıdır (eleman başına ~8 ms); .NET tarafındaki zaman aşımı 10 dakikadır.
