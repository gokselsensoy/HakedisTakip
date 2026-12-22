# Kod yapısı ve kurallar

Kararların gerekçeleri [docs/adr](docs/adr/README.md) altındadır; burada günlük geliştirmede gereken kurallar var.

```
src/
  Host/WebApi              Başlangıç noktası: modülleri bağlar, hata sözleşmesi, SignalR, Hangfire, demo verisi
  SharedKernel             Modüllerin ortak değer tipleri (PozCode, MeasureUnit)
  BuildingBlocks/          Modüllerin ortak altyapısı: SeedWork, pipeline'lar, ModuleDbContext, outbox, firma bağlamı
  Modules/
    ProgressPayment/       Hakediş: Domain, Application, Infrastructure, Contracts
    Projects/              Projeler: Module, Contracts
    Catalog/               Tarihli birim fiyat listeleri
    Identity/              Firmalar, kullanıcılar, roller, oturum
tests/                     ProgressPayment.UnitTests, Catalog.UnitTests, ArchitectureTests, IntegrationTests
web/                       React arayüzü
deploy/                    Docker Compose, Caddy, sunucu kurulumu
```

## Modül sınırları

- Bir modül başka modülün yalnız `*.Contracts` projesine referans verir. `ArchitectureTests` bunu proje dosyalarından denetler.
- Her modülün kendi şeması ve `ModuleDbContext`'ten türeyen DbContext'i vardır. Şemalar arası foreign key ve join yoktur.
- Modüller arası bildirim, `Contracts` içindeki bir `IIntegrationEvent` ile outbox üzerinden gider. Teslimat en az bir kezdir.

## Firma yalıtımı

- Her aggregate `ITenantEntity`'dir (çoğunlukla `TenantAggregateRoot`'tan türer). `TenantId` elle atanmaz, interceptor yazar.
- Sorgular firmaya göre kendiliğinden süzülür. `IgnoreQueryFilters()` parametresiz **kullanılmaz**; gerekiyorsa filtre adı verilir: `IgnoreQueryFilters([QueryFilters.SoftDelete])`.
- Tekil index'ler `TenantId` ile başlar.
- `ICurrentTenant.Use(...)` yalnız arka plan işleri içindir.

## İstekler

- Controller ince kalır ve `ISender.Send` çağırır. İstisna `AuthController`: pipeline istekleri logladığı için parola MediatR'dan geçirilmez.
- Yazan her uç nokta `[Authorize(Policy = Permissions.X)]` taşır. Belirtilmezse oturum yine de zorunludur.
- Doğrulama FluentValidation ile, iş kuralı domain'de.

## Hata sözleşmesi

Her hata aynı biçimde döner (`src/Host/WebApi/Contracts/ErrorResponse.cs`): `errorCode`, `message`, `traceId`, `statusCode`, varsa `errors[]`.

- Çıplak `Exception` fırlatılmaz; `NotFoundException` veya kod taşıyan bir `DomainException` kullanılır.
- Metin tek yerde, `GlobalExceptionHandlingMiddleware` içinde dile göre çözülür. Yeni hata kodu eklenince iki `.resx` dosyasına da çevirisi eklenir.
- 500 hatasında ayrıntı istemciye verilmez; `debugDetail` yalnız Development ortamında dolar.
- `traceId`, `X-Correlation-Id` başlığıyla ve log satırlarındaki `CorrelationId` ile aynıdır.

## Migration eklemek

```bash
dotnet ef migrations add <Ad> --project src/Modules/<Modül projesi> --startup-project src/Host/WebApi --context <Modül>DbContext -o Migrations
```

Uygulama `Database:MigrateOnStartup` açıksa migration'ları başlangıçta sırayla uygular (`DatabaseMigrator`). Model ile migration'ların farklılaşması entegrasyon testinde yakalanır.
