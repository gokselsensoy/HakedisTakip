# Demo sunucusu

Docker kurulu tek bir Linux sunucu yeterlidir. Caddy, HTTPS sertifikasını alan adına göre kendisi alır.

## İlk kurulum

1. Alan adının A kaydını sunucuya yönlendirin; 80 ve 443 portlarını açın.
2. Docker'ı kurun ve dağıtım kullanıcısını `docker` grubuna ekleyin.
3. Kullanıcının ev klasöründe `hakedistakip` klasörünü açın, `.env.example` dosyasını oraya `.env` adıyla kopyalayıp
   doldurun (parola için `openssl rand -hex 24`, ardından `chmod 600 .env`).
4. GHCR paketleri (uygulama ve worker) özelse sunucuda bir kez `docker login ghcr.io` yapın veya paketleri herkese açın.
5. GitHub deposunda:
   - Değişkenler: `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_DOMAIN`, `DEPLOY_ENABLED=true`
   - Gizli değerler: `DEPLOY_SSH_KEY`, `DEPLOY_KNOWN_HOSTS` (`ssh-keyscan <sunucu>` çıktısı)

Bundan sonra `main`e her push; testler, imaj ve dağıtım adımlarından geçer.

## Bilinmesi gerekenler

- Demo firmasının verisi her gece 03.00'te silinip yeniden oluşturulur; başka firmaların verisine dokunulmaz.
- Kayıt (`Identity:RegistrationEnabled`) kapalıdır; e-posta doğrulaması eklenmeden açılmamalıdır.
- IFC geometrisini `aec-worker` hesaplar; dışarıya kapalıdır. Kapalıyken modeller yine okunur, yalnız kalıp alanı ve
  geometri kontrolü eksik kalır.
- Yedekler aynı sunucuda, `backups/` klasöründedir (son yedi gün). Gerçek müşteri verisi için sunucu dışına da
  kopyalanmalıdır. Geri yükleme:
  `docker compose exec -T db pg_restore -U hakedis -d hakedis --clean --if-exists < backups/<dosya>`
  Yüklenen dosyalar ayrı arşivdedir (`dosyalar-*.tar.gz`); `files` volume'una açılır.
- Geri alma: `.env` içindeki `APP_IMAGE` ve `WORKER_IMAGE` etiketlerini önceki commit'e çevirip `docker compose up -d`. Veritabanı şeması geri
  alınmaz.
