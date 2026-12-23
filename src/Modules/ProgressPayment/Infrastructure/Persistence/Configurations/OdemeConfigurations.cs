using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    internal static class OdemeKosullariMapping
    {
        public static void Map(OwnedNavigationBuilder<Sozlesme, OdemeKosullari> o)
        {
            o.Property(x => x.VadeGun).HasColumnName("OdemeVadeGun").IsRequired();
            o.Property(x => x.GeciciKabulIadeOrani).HasColumnName("GeciciKabulIadeOrani").HasPrecision(5, 4).IsRequired();
            // Tek metin kolonu: "Fatura,SgkBildirgesi"
            o.Property(x => x.Belgeler).HasColumnName("OdemeBelgeleri").HasMaxLength(200).IsRequired()
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<OdemeBelgesi>).ToList(),
                    new ValueComparer<IReadOnlyList<OdemeBelgesi>>(
                        (a, b) => a!.SequenceEqual(b!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()));
        }
    }

    public class TeminatIadesiConfiguration : IEntityTypeConfiguration<TeminatIadesi>
    {
        public void Configure(EntityTypeBuilder<TeminatIadesi> builder)
        {
            builder.ToTable("TeminatIadeleri");
            builder.HasKey(i => i.Id);
            builder.Property(i => i.Tur).HasConversion<string>().HasMaxLength(20);
            builder.Property(i => i.Tutar).HasPrecision(18, 2);
            builder.Property(i => i.Aciklama).HasMaxLength(TeminatIadesi.AciklamaMaxLength);
            builder.HasOne<Sozlesme>().WithMany().HasForeignKey(i => i.SozlesmeId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(i => new { i.SozlesmeId, i.No }).IsUnique().HasFilter("\"IsDeleted\" = false");
        }
    }

    public class OdemeTakibiConfiguration : IEntityTypeConfiguration<OdemeTakibi>
    {
        public void Configure(EntityTypeBuilder<OdemeTakibi> builder)
        {
            builder.ToTable("OdemeTakipleri");
            builder.HasKey(t => t.Id);
            builder.Property(t => t.FaturaNo).HasMaxLength(OdemeTakibi.FaturaNoMaxLength);
            builder.Ignore(t => t.OdenenTutar);
            builder.OwnsMany(t => t.Belgeler, b =>
            {
                b.ToJson("Belgeler");
                b.Property(x => x.Belge).HasConversion<string>();
            });
            builder.HasMany(t => t.Odemeler).WithOne().HasForeignKey(o => o.OdemeTakibiId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(t => t.Odemeler).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.HasOne<Hakedis>().WithMany().HasForeignKey(t => t.HakedisId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(t => t.HakedisId).IsUnique();
        }
    }

    public class OdemeKaydiConfiguration : IEntityTypeConfiguration<OdemeKaydi>
    {
        public void Configure(EntityTypeBuilder<OdemeKaydi> builder)
        {
            builder.ToTable("Odemeler");
            builder.HasKey(o => o.Id);
            builder.Property(o => o.Tutar).HasPrecision(18, 2);
            builder.Property(o => o.Aciklama).HasMaxLength(OdemeTakibi.AciklamaMaxLength);
            // Aynı anda girilen iki ödeme kalan tutarı aşamaz: ikincisi burada düşer.
            builder.HasIndex(o => new { o.OdemeTakibiId, o.Sira }).IsUnique();
        }
    }
}
