using Domain.Entities.Projeler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ProjeConfiguration : IEntityTypeConfiguration<Proje>
    {
        public void Configure(EntityTypeBuilder<Proje> builder)
        {
            builder.ToTable("Projeler");
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Kod).IsRequired().HasMaxLength(30);
            builder.Property(p => p.Ad).IsRequired().HasMaxLength(200);
            builder.Property(p => p.Konum).HasMaxLength(300);

            // Soft delete'li kayıtlar unique kontrolüne takılmasın.
            builder.HasIndex(p => p.Kod).IsUnique().HasFilter("\"IsDeleted\" = false");
        }
    }
}
