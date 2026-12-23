using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    public class SozlesmeConfiguration : IEntityTypeConfiguration<Sozlesme>
    {
        public void Configure(EntityTypeBuilder<Sozlesme> builder)
        {
            builder.ToTable("Sozlesmeler");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.SozlesmeNo).IsRequired().HasMaxLength(50);
            builder.Property(s => s.Konu).IsRequired().HasMaxLength(500);
            builder.Property(s => s.Durum).HasConversion<string>().HasMaxLength(20);
            builder.Ignore(s => s.SozlesmeBedeli);
            builder.Ignore(s => s.IlkSozlesmeBedeli);
            builder.Ignore(s => s.IsArtisiOrani);
            OnayAsamalariMapping.Map(builder.Property(s => s.OnayAsamalari));

            // Fiyat farkı hükümleri ve iş programı yalnız sözleşmeyle birlikte okunur ve yazılır; ayrı tablo gerekmez.
            builder.OwnsOne(s => s.FiyatFarki, f =>
            {
                f.ToJson("FiyatFarki");
                f.OwnsMany(x => x.Bilesenler);
            });
            builder.OwnsMany(s => s.IsProgrami, p => p.ToJson("IsProgrami"));

            builder.OwnsOne(s => s.HesapProfili, HesapProfiliMapping.Map);
            builder.OwnsOne(s => s.OdemeKosullari, OdemeKosullariMapping.Map);
            builder.Navigation(s => s.OdemeKosullari).IsRequired();
            builder.Ignore(s => s.KabulTarihleri);
            builder.Ignore(s => s.KesinHakedisAcilabilir);

            // Proje başka modülün şemasında: veritabanı FK'si yok, varlığı sözleşme açılırken IProjectDirectory ile doğrulanır.
            builder.HasOne<Taseron>().WithMany().HasForeignKey(s => s.TaseronId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(s => s.Kalemler)
                .WithOne()
                .HasForeignKey(k => k.SozlesmeId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(s => s.Kalemler).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(s => new { s.ProjeId, s.SozlesmeNo }).IsUnique().HasFilter("\"IsDeleted\" = false");
        }
    }

    public class SozlesmeKalemiConfiguration : IEntityTypeConfiguration<SozlesmeKalemi>
    {
        public void Configure(EntityTypeBuilder<SozlesmeKalemi> builder)
        {
            builder.ToTable("SozlesmeKalemleri");
            builder.HasKey(k => k.Id);
            builder.Property(k => k.PozNo).IsRequired().HasMaxLength(50);
            builder.Property(k => k.Tanim).IsRequired().HasMaxLength(500);
            builder.Property(k => k.Birim).IsRequired().HasMaxLength(20);
            builder.Property(k => k.Miktar).HasPrecision(18, 3);
            builder.Property(k => k.BirimFiyat).HasPrecision(18, 2);
            builder.Property(k => k.IlkMiktar).HasPrecision(18, 3);
            builder.Ignore(k => k.Tutar);
            builder.Ignore(k => k.IlkTutar);

            builder.HasIndex(k => new { k.SozlesmeId, k.PozNo }).IsUnique();
        }
    }
}
