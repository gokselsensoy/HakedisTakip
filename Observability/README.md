# Loglar

Uygulama Serilog ile **konsola** yazar; Docker'da `docker compose logs app` ile okunur. Development ortamında ek olarak `logs/` klasörüne günlük dosya yazılır.

- Her satırda `CorrelationId` bulunur ve hata yanıtındaki `traceId` ile aynıdır: kullanıcının ilettiği değerle ilgili log satırları bulunur.
- Bir hedefe yazılamazsa hata `[Serilog SelfLog]` önekiyle stderr'e düşer.

## Merkezi log (isteğe bağlı)

`Elastic.Serilog.Sinks` paketi yüklüdür. `Serilog:WriteTo` altına `Elasticsearch` hedefi eklenince loglar oraya da gider; `grafana/projectbase-api-overview.json` bu veriye bakan başlangıç panosudur. Tek sunuculu demoda kullanılmıyor.
