namespace BuildingBlocks.Application.Services
{
    public record StoredFile(string Key, long Size, string Sha256);

    /// <summary>
    /// Yüklenen dosyaların içeriği. Veritabanında yalnız künye durur. Uygulama disk üzerindedir (tek sunucu);
    /// birden çok sunucuda S3 uyumlu bir uygulama yazılır.
    /// </summary>
    public interface IFileStorage
    {
        /// <summary>İçeriği firmanın klasörüne yazar. Anahtarı sunucu üretir; kullanıcının dosya adı yola karışmaz.</summary>
        Task<StoredFile> SaveAsync(Guid tenantId, Stream content, CancellationToken cancellationToken = default);

        Task<Stream> OpenAsync(string key, CancellationToken cancellationToken = default);
        Task DeleteAsync(string key, CancellationToken cancellationToken = default);
        Task DeleteTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    }
}
