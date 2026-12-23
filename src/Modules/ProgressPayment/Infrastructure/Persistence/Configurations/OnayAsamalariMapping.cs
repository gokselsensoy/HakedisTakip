using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.ProgressPayment.Domain.Enums;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    internal static class OnayAsamalariMapping
    {
        /// <summary>Aşama listesini tek metin kolonunda saklar: "Saha,TeknikOfis".</summary>
        public static void Map(PropertyBuilder<IReadOnlyList<OnayAsamasi>> property) => property
            .HasColumnName("OnayAsamalari").HasMaxLength(100)
            .HasConversion(
                v => string.Join(',', v),
                v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<OnayAsamasi>).ToList(),
                new ValueComparer<IReadOnlyList<OnayAsamasi>>(
                    (a, b) => a!.SequenceEqual(b!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()));
    }
}
