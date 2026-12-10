# HakedisTakip

İnşaat projelerinde **ana yüklenici ile taşeronlar arasındaki hakedişleri** (aylık ilerleme ödemelerini) takip eden bir web uygulaması: .NET 10 API + React arayüzü. Sözleşme kalemlerini, her dönem yapılan imalatı, kesintileri ve onay sürecini yönetir; hakediş raporunu Excel ve PDF olarak üretir.

> **EN:** A .NET 10 + React web app for tracking subcontractor progress payments (*hakediş*) on construction projects: unit-price contracts with bill-of-quantities items, cumulative quantity entry per period, VAT / withholding / retention deductions, a draft → review → approved workflow, and Excel/PDF payment reports. Backend built with DDD, CQRS (MediatR), EF Core and PostgreSQL; frontend with React, TypeScript, Mantine and TanStack Query.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![React](https://img.shields.io/badge/React-19-61DAFB) ![TypeScript](https://img.shields.io/badge/TypeScript-7-3178C6) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791) ![Architecture](https://img.shields.io/badge/architecture-DDD%20%2B%20CQRS-informational)

![Hakediş ekranı: kümülatif miktar girişi, kesintiler ve icmal](docs/images/ui-hakedis-detay.png)

## Hakediş nedir?

İnşaatta taşeron, işin tamamını bitirdikten sonra değil, **her ay o ay yaptığı iş kadar** ödeme alır. Bu ödeme belgesine *hakediş* denir. Süreç şöyle işler:

1. Sözleşmede her iş kalemi bir **poz numarası, birim, birim fiyat ve miktarla** tanımlanır (ör. *C30 hazır beton, m³, 3.200 ₺, 400 m³*).
2. Her dönem sonunda sahada ölçülen **kümülatif** (başlangıçtan bugüne toplam) miktar girilir. Bu dönemin miktarı = kümülatif − önceki hakedişteki kümülatif.
3. İş tutarına KDV eklenir; KDV tevkifatı, teminat kesintisi ve malzeme/avans mahsubu gibi kesintiler düşülür → **net ödenecek tutar**.
4. Hakediş kontrol edilir, gerekirse düzeltme için reddedilir, onaylanınca kilitlenir ve ödeme ona göre yapılır.

Bu proje, çoğu şirkette hâlâ Excel dosyalarıyla yürüyen bu süreci kurallarıyla birlikte bir uygulamaya taşır.

## Özellikler

- **Projeler ve taşeronlar:** proje kodu ve taşeron vergi numarası tekil; vergi no 10 (VKN) veya 11 (TCKN) haneli olmalı.
- **Birim fiyatlı sözleşmeler:** poz bazında kalemler, KDV / KDV tevkifatı / teminat oranları. Sözleşme taslakken düzenlenir, aktifleştirilince kalemleri kilitlenir.
- **Hakedişler:** dönem bazında kümülatif miktar girişi, önceki/bu dönem/toplam miktar ve tutarların otomatik hesabı, ek kesintiler (ceza, malzeme mahsubu, avans mahsubu, gider mahsubu, diğer).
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

**Net ödenecek tutar** = bu dönem iş tutarı + KDV − KDV tevkifatı − teminat kesintisi − diğer kesintiler

## Ekran görüntüleri

**Sözleşme:** birim fiyat cetveli ve dönem dönem hakedişler

![Sözleşme detayı](docs/images/ui-sozlesme-detay.png)

**Hakediş raporu (PDF):** icmal ve yapılan işler listesi. Bu dönem sütunları, kontrol eden kişinin ilk baktığı yer olduğu için vurgulanır.

![Hakediş raporu: icmal sayfası](docs/images/rapor-icmal.png)

![Hakediş raporu: yapılan işler listesi](docs/images/rapor-yapilan-isler.png)

## Mimari

Katmanlı **Domain-Driven Design** ve **CQRS** yapısı:

```
Domain          Entity'ler ve aggregate'ler (Sozlesme, Hakedis...), value object'ler,
                iş kuralları, domain event'leri. Dış bağımlılığı yok.
Application     Komutlar ve sorgular (MediatR), FluentValidation doğrulamaları,
                pipeline'lar (doğrulama, komut başına transaction, performans logu),
                DTO'lar ve elle yazılmış mapping'ler.
Infrastructure  EF Core + PostgreSQL, repository'ler, sorgu repository'leri,
                Excel (ClosedXML) ve PDF (QuestPDF) rapor üreticileri.
Integration     SignalR bildirimleri gibi dış servis implementasyonları.
WebApi          Controller'lar, kimlik doğrulama, yerelleştirme, hata yönetimi,
                Swagger, Hangfire, Serilog.
tests/          Domain birim testleri (xUnit).
web/            React + TypeScript arayüzü (Vite, Mantine, TanStack Query, React Router).
```

Birkaç tasarım kararı:

- **Tutarlar veritabanında saklanmaz, domain'de hesaplanır.** Hakedişte sadece miktarlar ve oranlar tutulur; API yanıtındaki, Excel'deki ve PDF'teki her rakam aynı hesaplama kuralından gelir.
- **Kümülatif giriş.** Sahada ölçülen şey "bu ay ne kadar döküldü" değil "bugüne kadar toplam ne kadar döküldü"dür. Bu dönem miktarı ondan türetilir; böylece önceki dönemdeki hatalı ölçümler sonraki hakedişte doğal olarak düzeltilir.
- **AutoMapper yok.** Entity → DTO dönüşümleri elle yazıldı. Alan adı değişikliği çalışma anında değil, derleme anında yakalanır.
- **Arayüz hesap yapmaz, sadece önizler.** Miktar girerken tutarlar anlık gösterilir ama kaydedilen her rakam sunucuda domain kuralıyla hesaplanır; iş kuralı ihlalleri sunucunun Türkçe hata mesajıyla gösterilir.
- **Rapor formatları ayrı sınıflar.** Her format bir `IHakedisRaporuOlusturucu` implementasyonu. Yeni format eklemek için tek bir sınıf yazıp DI'a kaydetmek yeterli.

## Teknolojiler

**Backend:** .NET 10 · ASP.NET Core · EF Core 10 · PostgreSQL (Npgsql) · MediatR · FluentValidation · ClosedXML · QuestPDF · SignalR · Hangfire · Serilog · Swagger · xUnit

**Frontend:** React 19 · TypeScript · Vite · Mantine · TanStack Query · React Router

## Kurulum

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js 22+](https://nodejs.org/), PostgreSQL 14+ ve EF Core araçları (`dotnet tool install --global dotnet-ef`).

1. **Veritabanı bağlantısı.** Şifre repoda tutulmaz; .NET User Secrets kullanılır:

   ```bash
   cd WebApi
   dotnet user-secrets set "ConnectionStrings:DefaultConnection"  "Host=localhost;Port=5432;Database=HakedisTakip;Username=postgres;Password=<şifre>"
   dotnet user-secrets set "ConnectionStrings:HangfireConnection" "Host=localhost;Port=5432;Database=HakedisTakipHangfire;Username=postgres;Password=<şifre>"
   cd ..
   ```

2. **Veritabanlarını oluştur.** Uygulama veritabanını migration'lar oluşturur; Hangfire veritabanı boş olarak önceden var olmalıdır:

   ```bash
   createdb -U postgres HakedisTakipHangfire
   dotnet ef database update --project Infrastructure --startup-project WebApi
   ```

3. **API'yi çalıştır:**

   ```bash
   dotnet run --project WebApi --launch-profile http
   ```

   Swagger: http://localhost:5219/swagger

4. **Arayüzü çalıştır** (ayrı bir terminalde):

   ```bash
   cd web
   npm install
   npm run dev
   ```

   Uygulama: http://localhost:5173. Geliştirme sunucusu `/api` isteklerini 5219 portundaki API'ye yönlendirir, CORS ayarı gerekmez.

Geliştirme ortamında (`appsettings.Development.json` → `Auth:UseDevelopmentAuth: true`) her istek sabit bir test kullanıcısıyla kimliği doğrulanmış sayılır; kimlik sağlayıcısı (IdP) kurmadan denenebilir. Bu kısayol `Development` dışındaki ortamlarda devre dışıdır.

## API

| Metot | Uç nokta | Açıklama |
|---|---|---|
| `POST` | `/api/projeler` | Proje oluştur |
| `GET` | `/api/projeler`, `/api/projeler/{id}` | Projeleri listele / getir |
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

Domain testleri; miktar ve tutar hesaplarını, yuvarlamayı, önceki hakedişten devralmayı, durum geçişlerini ve iş kuralı ihlallerini kapsar.

## Kapsam dışı (şimdilik)

- Kamu ihalelerindeki fiyat farkı hesabı ve resmi hakediş formatları
- İş artışı / sözleşme dışı yeni pozlar
- Metraj cetvelleri ve ataşmanlar (ölçüm detayı, fotoğraf)
- Kullanıcı ve yetki yönetimi (şu an geliştirme ortamında sabit bir test kullanıcısı kullanılıyor)

## Lisans notu

PDF üretimi için kullanılan [QuestPDF](https://www.questpdf.com/license/), bireyler ve yıllık geliri 1 milyon USD'nin altındaki şirketler için ücretsiz Community lisansıyla kullanılmaktadır; daha büyük şirketlerde ticari kullanım ücretli lisans gerektirir.
