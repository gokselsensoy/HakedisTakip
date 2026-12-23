using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Taseronlar
{
    /// <summary>Ana yükleniciye iş yapan alt yüklenici firma.</summary>
    public class Taseron : TenantAggregateRoot
    {
        public string Unvan { get; private set; } = null!;
        /// <summary>Şirketler için 10 haneli vergi no, şahıs firmaları için 11 haneli TCKN.</summary>
        public string VergiNo { get; private set; } = null!;
        public string? YetkiliKisi { get; private set; }
        public string? Telefon { get; private set; }
        public string? Eposta { get; private set; }

        // Yalnız e-fatura taslağında kullanılır; boş olabilir.
        public string? VergiDairesi { get; private set; }
        public string? Adres { get; private set; }
        public string? Ilce { get; private set; }
        public string? Il { get; private set; }

        private Taseron() { }

        public static Taseron Olustur(string unvan, string vergiNo, string? yetkiliKisi, string? telefon, string? eposta)
        {
            if (string.IsNullOrWhiteSpace(unvan))
                throw new DomainException("Taşeron unvanı boş olamaz.", DomainErrorCodes.GecersizDeger);

            vergiNo = vergiNo?.Trim() ?? string.Empty;
            if (vergiNo.Length is not (10 or 11) || !vergiNo.All(char.IsDigit))
                throw new DomainException("Vergi no 10, TCKN 11 haneli olmalıdır.", DomainErrorCodes.GecersizDeger);

            return new Taseron
            {
                Id = Guid.NewGuid(),
                Unvan = unvan.Trim(),
                VergiNo = vergiNo,
                YetkiliKisi = yetkiliKisi?.Trim(),
                Telefon = telefon?.Trim(),
                Eposta = eposta?.Trim()
            };
        }

        public void Guncelle(string unvan, string? yetkiliKisi, string? telefon, string? eposta, string? vergiDairesi, string? adres, string? ilce, string? il)
        {
            if (string.IsNullOrWhiteSpace(unvan))
                throw new DomainException("Taşeron unvanı boş olamaz.", DomainErrorCodes.GecersizDeger);
            static string? Temizle(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
            Unvan = unvan.Trim();
            YetkiliKisi = Temizle(yetkiliKisi);
            Telefon = Temizle(telefon);
            Eposta = Temizle(eposta);
            VergiDairesi = Temizle(vergiDairesi);
            Adres = Temizle(adres);
            Ilce = Temizle(ilce);
            Il = Temizle(il);
        }
    }
}
