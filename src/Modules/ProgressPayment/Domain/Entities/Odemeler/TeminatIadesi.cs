using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using Modules.ProgressPayment.Domain.Hesaplama;

namespace Modules.ProgressPayment.Domain.Entities.Odemeler
{
    /// <summary>Taşerona geri ödenen teminat. Yanlış girilen kayıt silinip yeniden girilir.</summary>
    public class TeminatIadesi : TenantAggregateRoot
    {
        public const int AciklamaMaxLength = 500;

        public Guid SozlesmeId { get; private set; }
        public int No { get; private set; }
        public TeminatTuru Tur { get; private set; }
        public decimal Tutar { get; private set; }
        public DateOnly Tarih { get; private set; }
        public string? Aciklama { get; private set; }

        private TeminatIadesi() { }

        /// <param name="defter">Bu iade eklenmeden önceki teminat durumu.</param>
        public TeminatIadesi(Guid sozlesmeId, int no, TeminatTuru tur, decimal tutar, DateOnly tarih, string? aciklama, IReadOnlyList<TeminatSatiri> defter)
        {
            if (tutar <= 0 || ParaHesabi.Yuvarla(tutar) != tutar)
                throw new DomainException("İade tutarı sıfırdan büyük ve kuruş hassasiyetinde olmalıdır.", DomainErrorCodes.GecersizDeger);
            if (tutar > (defter.FirstOrDefault(s => s.Tur == tur)?.IadeEdilebilir ?? 0))
                throw new DomainException("İade tutarı, iadesi gelmiş teminatı aşıyor.", DomainErrorCodes.TeminatIadesiFazla);

            Id = Guid.NewGuid();
            SozlesmeId = sozlesmeId;
            No = no;
            Tur = tur;
            Tutar = tutar;
            Tarih = tarih;
            Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();
        }
    }
}
