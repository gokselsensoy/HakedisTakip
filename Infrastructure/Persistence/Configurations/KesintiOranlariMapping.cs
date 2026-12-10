using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal static class KesintiOranlariMapping
    {
        /// <summary>KesintiOranlari value object'ini sahibinin tablosuna kolon olarak gömer.</summary>
        public static void Map<TOwner>(OwnedNavigationBuilder<TOwner, KesintiOranlari> o) where TOwner : class
        {
            o.Property(x => x.TeminatOrani).HasColumnName("TeminatOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.KdvOrani).HasColumnName("KdvOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.KdvTevkifatOrani).HasColumnName("KdvTevkifatOrani").HasPrecision(5, 4).IsRequired();
        }
    }
}
