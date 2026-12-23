using BuildingBlocks.Domain.SeedWork;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Denetim
{
    /// <summary>
    /// Firmanın denetim zincirindeki bir halka. Her kaydın özeti bir öncekinin özetini de içerir; aradan kayıt silinir
    /// veya değiştirilirse zincir o noktada kopar. Güncelleme ve silmeyi ayrıca veritabanı trigger'ı engeller.
    /// </summary>
    public class DenetimKaydi : ITenantEntity
    {
        public Guid TenantId { get; private set; }
        public long Sira { get; private set; }
        public DateTime Zaman { get; private set; }
        public Guid? KullaniciId { get; private set; }
        public string KullaniciAdi { get; private set; } = null!;
        public string Islem { get; private set; } = null!;
        public Guid? KayitId { get; private set; }
        /// <summary>Komutun içeriği. jsonb değil metin: jsonb anahtarları yeniden sıralar ve özeti bozar.</summary>
        public string Veri { get; private set; } = null!;
        public string OncekiHash { get; private set; } = null!;
        public string Hash { get; private set; } = null!;

        public static readonly string Baslangic = new('0', 64);

        private DenetimKaydi() { }

        public DenetimKaydi(Guid tenantId, DenetimKaydi? onceki, Guid? kullaniciId, string kullaniciAdi, string islem, Guid? kayitId, string veri)
        {
            TenantId = tenantId;
            Sira = (onceki?.Sira ?? 0) + 1;
            var simdi = DateTime.UtcNow;
            Zaman = simdi.AddTicks(-(simdi.Ticks % TimeSpan.TicksPerMicrosecond)); // PostgreSQL mikrosaniye saklar
            KullaniciId = kullaniciId;
            KullaniciAdi = kullaniciAdi;
            Islem = islem;
            KayitId = kayitId;
            Veri = veri;
            OncekiHash = onceki?.Hash ?? Baslangic;
            Hash = HashHesapla();
        }

        public string HashHesapla() => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new object?[]
            {
                OncekiHash, TenantId, Sira, DateTime.SpecifyKind(Zaman, DateTimeKind.Utc).ToString("O"), KullaniciId, KullaniciAdi, Islem, KayitId, Veri
            }))));
    }
}
