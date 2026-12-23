using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.Sozlesmeler
{
    /// <summary>
    /// Birim fiyat cetvelindeki bir satır (poz). Örn: "15.150.1005 - C30 hazır beton - m³ - 400 - 3.200 ₺"
    /// </summary>
    public class SozlesmeKalemi : Entity
    {
        public Guid SozlesmeId { get; private set; }
        public string PozNo { get; private set; } = null!;
        public string Tanim { get; private set; } = null!;
        public string Birim { get; private set; } = null!;
        /// <summary>Sözleşmenin ilk halindeki miktar; iş değişikliğiyle eklenen pozda 0.</summary>
        public decimal IlkMiktar { get; private set; }
        /// <summary>Onaylı iş değişiklikleri dahil güncel miktar.</summary>
        public decimal Miktar { get; private set; }
        public decimal BirimFiyat { get; private set; }

        public decimal Tutar => ParaHesabi.Yuvarla(Miktar * BirimFiyat);

        public decimal IlkTutar => ParaHesabi.Yuvarla(IlkMiktar * BirimFiyat);

        private SozlesmeKalemi() { }

        internal SozlesmeKalemi(Guid sozlesmeId, string pozNo, string tanim, string birim, decimal miktar, decimal birimFiyat)
        {
            Id = Guid.NewGuid();
            SozlesmeId = sozlesmeId;
            Guncelle(pozNo, tanim, birim, miktar, birimFiyat);
        }

        internal void Guncelle(string pozNo, string tanim, string birim, decimal miktar, decimal birimFiyat)
        {
            if (string.IsNullOrWhiteSpace(pozNo) || string.IsNullOrWhiteSpace(tanim) || string.IsNullOrWhiteSpace(birim))
                throw new DomainException("Poz no, tanım ve birim boş olamaz.", DomainErrorCodes.GecersizDeger);
            if (miktar <= 0)
                throw new DomainException("Sözleşme miktarı sıfırdan büyük olmalıdır.", DomainErrorCodes.GecersizDeger);
            if (birimFiyat <= 0)
                throw new DomainException("Birim fiyat sıfırdan büyük olmalıdır.", DomainErrorCodes.GecersizDeger);

            PozNo = pozNo.Trim();
            Tanim = tanim.Trim();
            Birim = birim.Trim();
            Miktar = miktar;
            IlkMiktar = miktar;
            BirimFiyat = birimFiyat;
        }

        /// <summary>İş değişikliğiyle eklenen kalem: ilk sözleşmede olmadığı için ilk miktarı sıfırdır.</summary>
        internal void SonradanEklendi() => IlkMiktar = 0;

        internal void MiktarDegistir(decimal fark)
        {
            if (Miktar + fark < 0)
                throw new DomainException("İş eksilişi sözleşme miktarını aşamaz.", DomainErrorCodes.GecersizDeger);
            Miktar += fark;
        }
    }
}
