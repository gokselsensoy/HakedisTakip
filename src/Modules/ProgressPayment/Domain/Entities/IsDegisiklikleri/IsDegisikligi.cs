using Modules.ProgressPayment.Domain.Common;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.ProgressPayment.Domain.Entities.IsDegisiklikleri
{
    /// <summary>
    /// İş artışı / eksilişi: sözleşme miktarlarını değiştiren veya sözleşmede olmayan poz (yeni birim fiyat) ekleyen
    /// taslak. Onaylanınca sözleşmeye bir kez uygulanır (<see cref="Sozlesmeler.Sozlesme.DegisiklikUygula"/>).
    /// </summary>
    public class IsDegisikligi : TenantAggregateRoot
    {
        public Guid SozlesmeId { get; private set; }
        public int No { get; private set; }
        public DateOnly Tarih { get; private set; }
        public string Gerekce { get; private set; } = null!;
        public IsDegisikligiDurumu Durum { get; private set; }

        /// <summary>Taslağı üreten kaynak (ör. onaylanan IFC revizyonu); aynı kaynaktan ikinci taslak açılmaz.</summary>
        public string? KaynakRef { get; private set; }

        private readonly List<IsDegisikligiSatiri> _satirlar = new();
        public IReadOnlyCollection<IsDegisikligiSatiri> Satirlar => _satirlar.AsReadOnly();

        /// <summary>Sözleşme bedeline net etkisi (artışlar − eksilişler).</summary>
        public decimal NetTutar => _satirlar.Sum(s => s.Tutar);

        private IsDegisikligi() { }

        public IsDegisikligi(Guid sozlesmeId, int no, DateOnly tarih, string gerekce, string? kaynakRef = null)
        {
            if (string.IsNullOrWhiteSpace(gerekce))
                throw new DomainException("İş değişikliğinin gerekçesi yazılmalıdır.", DomainErrorCodes.GecersizDeger);
            Id = Guid.NewGuid();
            SozlesmeId = sozlesmeId;
            No = no;
            Tarih = tarih;
            Gerekce = gerekce.Trim();
            KaynakRef = kaynakRef;
            Durum = IsDegisikligiDurumu.Taslak;
        }

        /// <param name="birimFiyat">Yeni pozda 0 olabilir: fiyat belirlenene kadar taslak bekler, ama onaylanamaz.</param>
        public void SatirEkle(string pozNo, string tanim, string birim, decimal miktarFarki, decimal birimFiyat)
        {
            TaslakOlmali();
            if (string.IsNullOrWhiteSpace(pozNo) || string.IsNullOrWhiteSpace(tanim) || string.IsNullOrWhiteSpace(birim) || miktarFarki == 0 || birimFiyat < 0)
                throw new DomainException("İş değişikliği satırı geçersiz.", DomainErrorCodes.GecersizDeger);
            if (_satirlar.Any(s => string.Equals(s.PozNo, pozNo.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new DomainException("Bu poz değişiklikte zaten var.", DomainErrorCodes.PozNoTekrar);
            _satirlar.Add(new IsDegisikligiSatiri(Id, pozNo.Trim(), tanim.Trim(), birim.Trim(), miktarFarki, birimFiyat));
        }

        public void SatirlariTemizle()
        {
            TaslakOlmali();
            _satirlar.Clear();
        }

        internal void OnaylandiIsaretle()
        {
            TaslakOlmali();
            Durum = IsDegisikligiDurumu.Onaylandi;
        }

        public void TaslakOlmali()
        {
            if (Durum != IsDegisikligiDurumu.Taslak)
                throw new DomainException("Onaylanmış iş değişikliği değiştirilemez.", DomainErrorCodes.IsDegisikligiKilitli);
        }
    }

    public class IsDegisikligiSatiri : Entity
    {
        public Guid IsDegisikligiId { get; private set; }
        public string PozNo { get; private set; } = null!;
        public string Tanim { get; private set; } = null!;
        public string Birim { get; private set; } = null!;
        public decimal MiktarFarki { get; private set; }
        public decimal BirimFiyat { get; private set; }

        public decimal Tutar => ParaHesabi.Yuvarla(MiktarFarki * BirimFiyat);

        private IsDegisikligiSatiri() { }

        internal IsDegisikligiSatiri(Guid isDegisikligiId, string pozNo, string tanim, string birim, decimal miktarFarki, decimal birimFiyat)
        {
            Id = Guid.NewGuid();
            IsDegisikligiId = isDegisikligiId;
            PozNo = pozNo;
            Tanim = tanim;
            Birim = birim;
            MiktarFarki = Math.Round(miktarFarki, 3, MidpointRounding.AwayFromZero);
            BirimFiyat = ParaHesabi.Yuvarla(birimFiyat);
        }
    }
}
