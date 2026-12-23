using Modules.ProgressPayment.Domain.Entities.Taseronlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    public class TaseronConfiguration : IEntityTypeConfiguration<Taseron>
    {
        public void Configure(EntityTypeBuilder<Taseron> builder)
        {
            builder.ToTable("Taseronlar");
            builder.HasKey(t => t.Id);
            builder.Property(t => t.Unvan).IsRequired().HasMaxLength(250);
            builder.Property(t => t.VergiNo).IsRequired().HasMaxLength(11);
            builder.Property(t => t.YetkiliKisi).HasMaxLength(150);
            builder.Property(t => t.Telefon).HasMaxLength(30);
            builder.Property(t => t.Eposta).HasMaxLength(150);
            builder.Property(t => t.VergiDairesi).HasMaxLength(100);
            builder.Property(t => t.Adres).HasMaxLength(300);
            builder.Property(t => t.Ilce).HasMaxLength(60);
            builder.Property(t => t.Il).HasMaxLength(60);

            builder.HasIndex(t => new { t.TenantId, t.VergiNo }).IsUnique().HasFilter("\"IsDeleted\" = false");
        }
    }
}
