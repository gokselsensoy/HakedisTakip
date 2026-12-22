# ADR-002 — Çok firmalı yapı: TenantId + global sorgu filtresi

Tarih: 20.12.2026 · Durum: Kabul

## Bağlam

Rakip hakediş ürünlerinde çok firmalı (multi-tenant) yapı standart. Mevcut kodda `TenantId` yok (bkz. `docs/discovery/01-kod-denetimi.md`).

## Seçenekler

1. Firma başına veritabanı — güçlü yalıtım, ama işletim maliyeti yüksek.
2. Firma başına şema — EF Core tarafından desteklenmiyor (Microsoft EF Core multi-tenancy belgesi, Haziran 2026).
3. **Tek veritabanı, her tabloda `TenantId` + EF Core global query filter.**

## Karar

Seçenek 3.

- Firmaya ait her aggregate `TenantId` taşır; `ICurrentTenant` istekteki kullanıcının firmasını verir.
- Her modülün DbContext'i `TenantId` filtresini otomatik uygular; kayıt sırasında `TenantId` bir interceptor ile atanır.
- Poz listeleri (`Catalog`) da firmaya aittir. *(22.12.2026 değişikliği: ilk karar ortak kütüphaneydi. Resmî listeyi depoda dağıtmıyoruz; listeyi her firma kendisi yüklüyor, bu yüzden ortak veri kalmadı.)*
- Entegrasyon testleri iki firmalı senaryoyla yalıtımı doğrular (Testcontainers + PostgreSQL).

## Sonuçlar

- Firma filtresi adlandırılmıştır; silinmiş kayıtlara bakan sorgu onu kapatmaz (ADR-008).
- Kimlik doğrulama ASP.NET Core Identity ile; kullanıcı bir firmaya ve role bağlıdır (Faz 2).
