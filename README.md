# HakedisTakip

İnşaat projelerinde **ana yüklenici ile taşeronlar arasındaki hakedişleri** (aylık ilerleme ödemelerini) takip eden bir web uygulaması: .NET 10 API + React arayüzü. Sözleşme kalemlerini, her dönem yapılan imalatı, kesintileri ve onay sürecini yönetir; hakediş raporunu Excel ve PDF olarak üretir.

> **EN:** A .NET 10 + React web app for tracking subcontractor progress payments (*hakediş*) on construction projects: unit-price contracts with bill-of-quantities items, cumulative quantity entry per period, VAT / withholding / retention deductions, a draft → review → approved workflow, and Excel/PDF payment reports. Backend built with DDD, CQRS (MediatR), EF Core and PostgreSQL; frontend with React, TypeScript, Mantine and TanStack Query.

[![CI](https://github.com/gokselsensoy/HakedisTakip/actions/workflows/ci.yml/badge.svg)](https://github.com/gokselsensoy/HakedisTakip/actions/workflows/ci.yml) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![React](https://img.shields.io/badge/React-19-61DAFB) ![TypeScript](https://img.shields.io/badge/TypeScript-7-3178C6) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791) ![Architecture](https://img.shields.io/badge/architecture-modular%20monolith-informational)

![Hakediş ekranı: kümülatif miktar girişi, kesintiler ve icmal](docs/images/ui-hakedis-detay.png)

## Hakediş nedir?

İnşaatta taşeron, işin tamamını bitirdikten sonra değil, **her ay o ay yaptığı iş kadar** ödeme alır. Bu ödeme belgesine *hakediş* denir. Süreç şöyle işler:

1. Sözleşmede her iş kalemi bir **poz numarası, birim, birim fiyat ve miktarla** tanımlanır (ör. *C30 hazır beton, m³, 3.200 ₺, 400 m³*).
2. Her dönem sonunda sahada ölçülen **kümülatif** (başlangıçtan bugüne toplam) miktar girilir. Bu dönemin miktarı = kümülatif − önceki hakedişteki kümülatif.
3. İş tutarına KDV eklenir (tahakkuk); stopaj, damga vergisi, KDV tevkifatı, avans mahsubu, gecikme cezası, teminat ve malzeme mahsubu gibi kesintiler düşülür → **ödenecek tutar**.
4. Hakediş kontrol edilir, gerekirse düzeltme için reddedilir, onaylanınca kilitlenir ve ödeme ona göre yapılır.

Bu proje, çoğu şirkette hâlâ Excel dosyalarıyla yürüyen bu süreci kurallarıyla birlikte bir uygulamaya taşır.

## Özellikler

- **Firmalar ve roller:** her firma yalnız kendi verisini görür. Yönetici, proje müdürü, teknik ofis, şantiye ve finans rolleri; hakedişi yalnız yönetici ve proje müdürü onaylar.
- **Birim fiyat kataloğu:** tarihli poz listeleri Excel veya CSV'den yüklenir. Sözleşmeye kalem eklerken poz, sözleşme tarihinde geçerli fiyatıyla önerilir. Depodaki örnek liste **temsilidir**, resmî birim fiyat değildir.
- **Projeler ve taşeronlar:** proje kodu ve taşeron vergi numarası firma içinde tekil; vergi no 10 (VKN) veya 11 (TCKN) haneli olmalı.
- **Birim fiyatlı sözleşmeler:** poz bazında kalemler ve sözleşmeye özgü **hesap profili**: özel taşeron veya kamu yapım işi; KDV tevkifatı (belirlenmiş alıcı / 5 M TL eşiği), stopaj, damga vergisi, teminat, avans ve gecikme cezası. Sözleşme taslakken düzenlenir, aktifleştirilince kalemleri kilitlenir.
- **Hakedişler:** dönem bazında kümülatif miktar girişi, önceki/bu dönem/toplam miktar ve tutarların otomatik hesabı, kurallardan otomatik kesintiler (stopaj, damga, tevkifat, avans mahsubu, gecikme cezası, teminat) ve elle kesintiler (malzeme/gider mahsubu, SGK ve vergi borcu, ceza, diğer).
- **Onay akışı:** `Taslak → Onayda → Onaylandı`; reddedilen hakediş gerekçesiyle taslağa döner. Onaylanınca SignalR ile anlık bildirim gönderilir.
- **Hakediş raporu (Excel / PDF):** icmal (özet + imza alanları) ve yapılan işler listesi. Onaylanmamış hakedişlerde "TASLAK" uyarısı basılır.
- **Web arayüzü:** sözleşme ve kalem yönetimi, hakediş açma, kümülatif miktar girişi (bu dönem miktarı ve tutarı yazarken anlık hesaplanır, sözleşme miktarı aşılınca uyarır), kesintiler, onaya gönderme / onaylama / gerekçeyle reddetme ve rapor indirme.
- **Türkçe / İngilizce hata mesajları:** her iş kuralı ihlali sabit bir hata koduyla ve `Accept-Language` başlığına göre yerelleştirilmiş mesajla döner.

## İş kuralları

Kurallar domain katmanında, entity'lerin içinde uygulanır; API'den hangi yolla gelinirse gelinsin atlanamaz.

| Kural | Hata kodu |
|---|---|
| Sadece **aktif** sözleşmeye hakediş yapılabilir | `SOZLESME_AKTIF_DEGIL` |
| Kalemi olmayan sözleşme aktifleştirilemez; aktif sözleşmenin kalemleri değişmez | `SOZLESME_KALEMI_YOK`, `SOZLESME_TASLAK_DEGIL` |
| Bir sözleşmede aynı poz numarası iki kez kullanılamaz | `POZ_NO_TEKRAR` |
| Önceki hakediş onaylanmadan yenisi açılamaz (aynı anda tek açık hakediş) | `ONCEKI_HAKEDIS_ONAYLANMAMIS` |
| Yeni dönem, önceki dönemin bitişinden sonra başlamalı | `HAKEDIS_DONEM_GECERSIZ` |
| Kümülatif miktar sözleşme miktarını aşamaz (iş artışı kapsam dışı) | `SOZLESME_MIKTARI_ASILDI` |
| Kümülatif miktar azaltılabilir: önceki dönemdeki fazla ölçümün düzeltilmesi | — |
| Sadece taslak hakediş düzenlenebilir; onaylanan hakediş kilitlenir | `HAKEDIS_DUZENLENEMEZ` |
| Hiç imalat veya kesinti girilmemiş hakediş onaya gönderilemez | `HAKEDIS_BOS` |
| "Önceki" değerler her zaman **son onaylı** hakedişten alınır | — |
| Sözleşme oranları hakediş açılırken kopyalanır (snapshot); sonradan değişse bile eski hakediş etkilenmez | — |
| Tutarlar kalem bazında 2 haneye yuvarlanır (yarımlar sıfırdan uzağa) | — |
| Avans tanımlı sözleşmede avans mahsubu otomatiktir, elle eklenemez | `AVANS_MAHSUBU_OTOMATIK` |
| Gecikme günü yalnız sözleşmede günlük ceza oranı tanımlıysa girilebilir | `GECIKME_CEZASI_TANIMSIZ` |

### Hesap motoru

Hakediş hesabı `src/Modules/ProgressPayment/Domain/Hesaplama/HakedisHesaplayici.cs` içinde yan etkisi olmayan bir fonksiyondur: girdi (hesap profili, önceki/kümülatif iş tutarı, ilk bedel, gecikme günü, elle kesintiler) → icmal. Ekran, Excel ve PDF aynı icmal satırlarını gösterir; hiçbir tutar iki yerde hesaplanmaz.

```
C = kümülatif iş − önceki iş        D = C × KDV        E = C + D (tahakkuk)
Ödenecek = E − (stopaj + damga + tevkifat + SGK/vergi borcu + avans mahsubu + gecikme cezası + teminat + diğer)
```

Her kural, formülü ve kaynağı: [docs/hesap-kurallari.md](docs/hesap-kurallari.md). Yuvarlama: [ADR-007](docs/adr/007-para-yuvarlama.md).

> **Uyarı:** Mevzuat kuralları ikincil kaynaklara dayanır ve mali müşavir kontrolünden geçmedi. Uygulama bir portföy çalışmasıdır; gerçek bir hakedişte kullanmadan önce kuralları SMMM/YMM'nize teyit ettirin.

## Ekran görüntüleri

**Sözleşme:** birim fiyat cetveli ve dönem dönem hakedişler

![Sözleşme detayı](docs/images/ui-sozlesme-detay.png)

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
  Catalog                Tarihli birim fiyat (poz) listeleri.
  Identity               Firmalar, kullanıcılar, roller, oturum.
src/BuildingBlocks       Ortak altyapı: firma filtresi, outbox, doğrulama ve transaction pipeline'ları.
src/SharedKernel         Ortak değer tipleri: PozCode, MeasureUnit.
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

**Backend:** .NET 10 · ASP.NET Core · EF Core 10 · PostgreSQL (Npgsql) · MediatR · FluentValidation · ClosedXML · QuestPDF · ASP.NET Core Identity · SignalR · Hangfire · Serilog · Swagger · xUnit · Testcontainers · NetArchTest

**Frontend:** React 19 · TypeScript · Vite · Mantine · TanStack Query · React Router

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

Tipik akış: proje ve taşeron oluştur → sözleşme oluştur, kalemleri ekle, aktifleştir → hakediş aç → kümülatif miktarları ve kesintileri gir → onaya gönder → onayla → raporu indir → bir sonraki dönemin hakedişini aç.

## Testler

```bash
dotnet test
```

Entegrasyon testleri [Testcontainers](https://testcontainers.com/) ile geçici bir PostgreSQL açar, bunun için Docker çalışıyor olmalıdır. Docker yoksa `TEST_POSTGRES` ortam değişkenine bir PostgreSQL bağlantı metni verin; testler orada kendi veritabanını oluşturup sonunda siler.

- **Mimari testler (6):** modül sınırları, domain'in altyapıdan bağımsızlığı, her aggregate'in bir firmaya ait olması.
- **Entegrasyon testleri (26):** firma yalıtımı, rol yetkileri, oturum, outbox, tarihe göre fiyat, demo sıfırlama, eski veritabanından yükseltme.
- **Fiyat dosyası testleri (16):** Türkçe sayı biçimleri, başlıkla sütun bulma, satır numaralı hatalar.

39 hakediş domain testi:
- **Davranış testleri:** miktar/tutar hesabı, önceki hakedişten devralma, durum geçişleri, iş kuralı ihlalleri.
- **17 altın senaryo** (`HakedisHesaplayiciAltinTestleri`, beklenen değerler elle hesaplanıp yorumda gösterildi): eşik altı ve üstü özel taşeron, eşik sınırı, belirlenmiş alıcı, iş artışıyla eşiğin aşılması, yıllara yaygın %5 ve raylı sistem %1 stopaj, kuruşlu kamu hakedişi, %20 avans → %30 mahsup ve bakiyenin sıfırlanması, küsuratlı mahsup oranı, gecikme cezası ve tavanı, damga, SGK/vergi borcu, taşeron zinciri, eksi düzeltme hakedişi.
- **Değişmez testleri:** rastgele girdilerle "ödenecek = tahakkuk − Σ kesinti" ve "Σ dönem mahsubu = avans".

## Kapsam dışı (şimdilik)

- Kamu ihalelerindeki fiyat farkı hesabı, kesin hakediş ve teminat iadesi
- İş artışı / sözleşme dışı yeni pozlar
- Metraj cetvelleri ve ataşmanlar (ölçüm detayı, fotoğraf)
- Kullanıcı davet etme, parola sıfırlama ve e-posta doğrulama (firma hesabı yalnız ilk yöneticiyle açılır)
- Değiştirilemez denetim kaydı ve çok aşamalı onay

## Lisans notu

PDF üretimi için kullanılan [QuestPDF](https://www.questpdf.com/license/), bireyler ve yıllık geliri 1 milyon USD'nin altındaki şirketler için ücretsiz Community lisansıyla kullanılmaktadır; daha büyük şirketlerde ticari kullanım ücretli lisans gerektirir.
