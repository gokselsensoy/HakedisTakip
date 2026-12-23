using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.Endeksler;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri;
using Modules.ProgressPayment.Domain.Entities.Sozlesmeler;
using Modules.ProgressPayment.Infrastructure.Persistence.Denetim;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    public class EndeksDegeriConfiguration : IEntityTypeConfiguration<EndeksDegeri>
    {
        public void Configure(EntityTypeBuilder<EndeksDegeri> builder)
        {
            builder.ToTable("EndeksDegerleri");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Kod).HasMaxLength(EndeksDegeri.KodMaxLength);
            builder.Property(e => e.Deger).HasPrecision(18, 6);
            builder.HasIndex(e => new { e.TenantId, e.Kod, e.Ay }).IsUnique();
        }
    }

    public class EkDosyaConfiguration : IEntityTypeConfiguration<EkDosya>
    {
        public void Configure(EntityTypeBuilder<EkDosya> builder)
        {
            builder.ToTable("EkDosyalar");
            builder.HasKey(d => d.Id);
            builder.Property(d => d.Tur).HasConversion<string>().HasMaxLength(20);
            builder.Property(d => d.Ad).HasMaxLength(EkDosya.AdMaxLength);
            builder.Property(d => d.IcerikTuru).HasMaxLength(100);
            builder.Property(d => d.DepoAnahtari).HasMaxLength(100);
            builder.Property(d => d.Sha256).HasMaxLength(64).IsFixedLength();
            builder.HasOne<Hakedis>().WithMany().HasForeignKey(d => d.HakedisId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class IsDegisikligiConfiguration : IEntityTypeConfiguration<IsDegisikligi>
    {
        public void Configure(EntityTypeBuilder<IsDegisikligi> builder)
        {
            builder.ToTable("IsDegisiklikleri");
            builder.HasKey(d => d.Id);
            builder.Property(d => d.Gerekce).HasMaxLength(1000);
            builder.Property(d => d.Durum).HasConversion<string>().HasMaxLength(20);
            builder.Property(d => d.KaynakRef).HasMaxLength(200);
            builder.Ignore(d => d.NetTutar);
            builder.HasOne<Sozlesme>().WithMany().HasForeignKey(d => d.SozlesmeId).OnDelete(DeleteBehavior.Cascade);
            builder.HasMany(d => d.Satirlar).WithOne().HasForeignKey(s => s.IsDegisikligiId).OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(d => d.Satirlar).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.HasIndex(d => new { d.SozlesmeId, d.No }).IsUnique().HasFilter("\"IsDeleted\" = false");
            builder.HasIndex(d => new { d.TenantId, d.KaynakRef }).IsUnique().HasFilter("\"IsDeleted\" = false AND \"KaynakRef\" IS NOT NULL");
        }
    }

    public class IsDegisikligiSatiriConfiguration : IEntityTypeConfiguration<IsDegisikligiSatiri>
    {
        public void Configure(EntityTypeBuilder<IsDegisikligiSatiri> builder)
        {
            builder.ToTable("IsDegisikligiSatirlari");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.PozNo).HasMaxLength(50);
            builder.Property(s => s.Tanim).HasMaxLength(500);
            builder.Property(s => s.Birim).HasMaxLength(20);
            builder.Property(s => s.MiktarFarki).HasPrecision(18, 3);
            builder.Property(s => s.BirimFiyat).HasPrecision(18, 2);
            builder.Ignore(s => s.Tutar);
        }
    }

    public class HakedisOnayKaydiConfiguration : IEntityTypeConfiguration<HakedisOnayKaydi>
    {
        public void Configure(EntityTypeBuilder<HakedisOnayKaydi> builder)
        {
            builder.ToTable("HakedisOnayKayitlari");
            builder.HasKey(k => k.Id);
            builder.Property(k => k.Islem).HasConversion<string>().HasMaxLength(20);
            builder.Property(k => k.Asama).HasConversion<string>().HasMaxLength(20);
            builder.Property(k => k.KullaniciAdi).HasMaxLength(150);
            builder.Property(k => k.Not).HasMaxLength(1000);
            // İki kişi aynı aşamayı aynı anda onaylarsa ikincisi burada düşer.
            builder.HasIndex(k => new { k.HakedisId, k.Sira }).IsUnique();
        }
    }

    public class HakedisFiyatFarkiConfiguration : IEntityTypeConfiguration<HakedisFiyatFarki>
    {
        public void Configure(EntityTypeBuilder<HakedisFiyatFarki> builder)
        {
            builder.ToTable("HakedisFiyatFarklari");
            builder.HasKey(f => f.Id);
            builder.Property(f => f.Tur).HasConversion<string>().HasMaxLength(20);
            builder.Property(f => f.IsTutari).HasPrecision(18, 2);
            builder.Property(f => f.DusulenAvans).HasPrecision(18, 2);
            builder.Property(f => f.Pn).HasPrecision(12, 6);
            builder.Property(f => f.Tutar).HasPrecision(18, 2);
        }
    }

    public class MetrajSatiriConfiguration : IEntityTypeConfiguration<MetrajSatiri>
    {
        public void Configure(EntityTypeBuilder<MetrajSatiri> builder)
        {
            builder.ToTable("MetrajSatirlari");
            builder.HasKey(m => m.Id);
            builder.Property(m => m.Aciklama).HasMaxLength(300);
            builder.Property(m => m.Adet).HasPrecision(18, 4);
            builder.Property(m => m.En).HasPrecision(18, 4);
            builder.Property(m => m.Boy).HasPrecision(18, 4);
            builder.Property(m => m.Yukseklik).HasPrecision(18, 4);
            builder.Property(m => m.Kaynak).HasConversion<string>().HasMaxLength(10);
            builder.Property(m => m.KaynakRef).HasMaxLength(200);
            builder.Ignore(m => m.Miktar);
            builder.HasOne<HakedisKalemi>().WithMany().HasForeignKey(m => m.HakedisKalemiId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class DenetimKaydiConfiguration : IEntityTypeConfiguration<DenetimKaydi>
    {
        public void Configure(EntityTypeBuilder<DenetimKaydi> builder)
        {
            builder.ToTable("DenetimKayitlari");
            builder.HasKey(k => new { k.TenantId, k.Sira });
            builder.Property(k => k.Sira).ValueGeneratedNever();
            builder.Property(k => k.KullaniciAdi).HasMaxLength(150);
            builder.Property(k => k.Islem).HasMaxLength(100);
            builder.Property(k => k.OncekiHash).HasMaxLength(64).IsFixedLength();
            builder.Property(k => k.Hash).HasMaxLength(64).IsFixedLength();
            builder.HasIndex(k => new { k.TenantId, k.KayitId });
        }
    }
}
