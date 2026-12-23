using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using Microsoft.EntityFrameworkCore;
using Modules.ProgressPayment.Application.Abstractions;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Denetim
{
    internal class DenetimKaydedici(ProgressPaymentDbContext context, ICurrentTenant tenant, ICurrentUserService user) : IDenetimKaydedici
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Türkçe karakterler okunur kalsın; HTML'e gömülmez
            Converters = { new JsonStringEnumConverter() }
        };

        // Komutun hangi kayda dokunduğu: ilk bulunan özellik.
        private static readonly string[] KayitAlanlari = ["HakedisId", "SozlesmeId", "Id"];

        public async Task KaydetAsync(object komut, object? sonuc, CancellationToken cancellationToken = default)
        {
            var tenantId = tenant.Id ?? throw new InvalidOperationException("Firma bilinmeden denetim kaydı yazılamaz.");
            // Aynı firmanın iki işlemi aynı anda zincire eklenmesin; kilit transaction bitince kalkar.
            await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenantId.ToString()}, 0))", cancellationToken);
            var onceki = await context.DenetimKayitlari.AsNoTracking().OrderByDescending(k => k.Sira).FirstOrDefaultAsync(cancellationToken);

            var tur = komut.GetType();
            var olusturulan = tur.Name.StartsWith("Create") ? sonuc as Guid? : null;
            var kayitId = olusturulan ?? KayitAlanlari.Select(a => tur.GetProperty(a)?.GetValue(komut)).OfType<Guid>().Cast<Guid?>().FirstOrDefault()
                ?? sonuc as Guid?;
            context.DenetimKayitlari.Add(new DenetimKaydi(tenantId, onceki,
                user.UserId == Guid.Empty ? null : user.UserId, user.FullName ?? "Sistem",
                tur.Name.Replace("Command", ""), kayitId, JsonSerializer.Serialize(komut, tur, Json)));
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
