using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    public class HakedisConfiguration : IEntityTypeConfiguration<Hakedis>
    {
        public void Configure(EntityTypeBuilder<Hakedis> builder)
        {
            builder.ToTable("Hakedisler");
            builder.HasKey(h => h.Id);
            builder.Property(h => h.Durum).HasConversion<string>().HasMaxLength(20);
            builder.Property(h => h.RedNotu).HasMaxLength(1000);

            // Hesaplanan tutarlar veritabanında saklanmaz; her zaman kalemlerden türetilir.
            builder.Ignore(h => h.BuDonemIsTutari);
            builder.Ignore(h => h.KumulatifIsTutari);
            builder.Ignore(h => h.KdvTutari);
            builder.Ignore(h => h.KdvTevkifatTutari);
            builder.Ignore(h => h.TeminatKesintisi);
            builder.Ignore(h => h.DigerKesintilerToplami);
            builder.Ignore(h => h.NetOdenecekTutar);
            builder.Ignore(h => h.HesapGirdisi);
            builder.Ignore(h => h.Icmal);
            builder.Ignore(h => h.FiyatFarkiTutari);
            builder.Ignore(h => h.FiyatFarkiBekliyor);
            builder.Ignore(h => h.BekleyenAsama);
            OnayAsamalariMapping.Map(builder.Property(h => h.OnayAsamalari));
            builder.Property(h => h.GuncelSozlesmeBedeli).HasPrecision(18, 2);
            builder.Property(h => h.OncekiFiyatFarki).HasPrecision(18, 2);

            builder.Property(h => h.IlkSozlesmeBedeli).HasPrecision(18, 2);
            builder.OwnsOne(h => h.HesapProfili, HesapProfiliMapping.Map);

            builder.HasOne<Sozlesme>().WithMany().HasForeignKey(h => h.SozlesmeId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(h => h.Kalemler).WithOne().HasForeignKey(k => k.HakedisId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(h => h.Kalemler).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasMany(h => h.Kesintiler).WithOne().HasForeignKey(k => k.HakedisId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(h => h.Kesintiler).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasMany(h => h.OnayKayitlari).WithOne().HasForeignKey(k => k.HakedisId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(h => h.OnayKayitlari).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.HasMany(h => h.FiyatFarklari).WithOne().HasForeignKey(f => f.HakedisId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(h => h.FiyatFarklari).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.HasMany(h => h.MetrajSatirlari).WithOne().HasForeignKey(m => m.HakedisId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(h => h.MetrajSatirlari).UsePropertyAccessMode(PropertyAccessMode.Field);

            // Bir sözleşmede her dönem numarası tek olmalı; eşzamanlı iki "yeni hakediş" isteğini de engeller.
            builder.HasIndex(h => new { h.SozlesmeId, h.DonemNo }).IsUnique();
        }
    }

    public class HakedisKalemiConfiguration : IEntityTypeConfiguration<HakedisKalemi>
    {
        public void Configure(EntityTypeBuilder<HakedisKalemi> builder)
        {
            builder.ToTable("HakedisKalemleri");
            builder.HasKey(k => k.Id);
            builder.Property(k => k.PozNo).IsRequired().HasMaxLength(50);
            builder.Property(k => k.Tanim).IsRequired().HasMaxLength(500);
            builder.Property(k => k.Birim).IsRequired().HasMaxLength(20);
            builder.Property(k => k.BirimFiyat).HasPrecision(18, 2);
            builder.Property(k => k.SozlesmeMiktari).HasPrecision(18, 3);
            builder.Property(k => k.OncekiKumulatifMiktar).HasPrecision(18, 3);
            builder.Property(k => k.KumulatifMiktar).HasPrecision(18, 3);

            builder.Ignore(k => k.BuDonemMiktari);
            builder.Ignore(k => k.OncekiTutar);
            builder.Ignore(k => k.KumulatifTutar);
            builder.Ignore(k => k.BuDonemTutari);
            builder.Ignore(k => k.GerceklesmeYuzdesi);

            builder.HasIndex(k => new { k.HakedisId, k.SozlesmeKalemiId }).IsUnique();
        }
    }

    public class HakedisKesintisiConfiguration : IEntityTypeConfiguration<HakedisKesintisi>
    {
        public void Configure(EntityTypeBuilder<HakedisKesintisi> builder)
        {
            builder.ToTable("HakedisKesintileri");
            builder.HasKey(k => k.Id);
            builder.Property(k => k.Tur).HasConversion<string>().HasMaxLength(30);
            builder.Property(k => k.Aciklama).IsRequired().HasMaxLength(500);
            builder.Property(k => k.Tutar).HasPrecision(18, 2);
        }
    }
}
