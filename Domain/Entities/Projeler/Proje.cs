using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities.Projeler
{
    /// <summary>İnşaat projesi (şantiye). Sözleşmeler bir projeye bağlıdır.</summary>
    public class Proje : FullAuditedEntity, IAggregateRoot
    {
        public string Kod { get; private set; } = null!;
        public string Ad { get; private set; } = null!;
        public string? Konum { get; private set; }
        public DateOnly? BaslangicTarihi { get; private set; }

        private Proje() { }

        public static Proje Olustur(string kod, string ad, string? konum, DateOnly? baslangicTarihi)
        {
            var proje = new Proje { Id = Guid.NewGuid() };
            proje.Guncelle(kod, ad, konum, baslangicTarihi);
            return proje;
        }

        public void Guncelle(string kod, string ad, string? konum, DateOnly? baslangicTarihi)
        {
            if (string.IsNullOrWhiteSpace(kod) || string.IsNullOrWhiteSpace(ad))
                throw new DomainException("Proje kodu ve adı boş olamaz.", DomainErrorCodes.GecersizDeger);

            Kod = kod.Trim().ToUpperInvariant();
            Ad = ad.Trim();
            Konum = string.IsNullOrWhiteSpace(konum) ? null : konum.Trim();
            BaslangicTarihi = baslangicTarihi;
        }
    }
}
