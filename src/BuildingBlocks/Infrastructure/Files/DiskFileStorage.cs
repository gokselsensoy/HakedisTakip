using BuildingBlocks.Application.Services;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace BuildingBlocks.Infrastructure.Files
{
    public partial class DiskFileStorage(IConfiguration configuration) : IFileStorage
    {
        private readonly string _root = Path.GetFullPath(
            configuration["FileStorage:Path"] is { Length: > 0 } path ? path : Path.Combine(AppContext.BaseDirectory, "files"));

        public async Task<StoredFile> SaveAsync(Guid tenantId, Stream content, CancellationToken cancellationToken = default)
        {
            var key = $"{tenantId:N}/{Guid.NewGuid():N}";
            var path = PathOf(key);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            try
            {
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                var buffer = new byte[81920];
                long size = 0;
                int read;
                while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    hash.AppendData(buffer, 0, read);
                    await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    size += read;
                }
                return new(key, size, Convert.ToHexStringLower(hash.GetHashAndReset()));
            }
            catch
            {
                File.Delete(path); // yarım kalan yükleme diskte kalmasın
                throw;
            }
        }

        public Task<Stream> OpenAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream>(new FileStream(PathOf(key), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true));

        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            File.Delete(PathOf(key));
            return Task.CompletedTask;
        }

        public Task DeleteTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            var directory = Path.Combine(_root, tenantId.ToString("N"));
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            return Task.CompletedTask;
        }

        private string PathOf(string key) =>
            KeyFormat().IsMatch(key) ? Path.Combine(_root, key) : throw new ArgumentException("Dosya anahtarı geçersiz.", nameof(key));

        [GeneratedRegex("^[0-9a-f]{32}/[0-9a-f]{32}$")]
        private static partial Regex KeyFormat();
    }
}
