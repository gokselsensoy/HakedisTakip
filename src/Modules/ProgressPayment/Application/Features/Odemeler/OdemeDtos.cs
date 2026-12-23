using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Entities.Odemeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.Hesaplama;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Application.Features.Odemeler;

/// <param name="Aranan">Sözleşme bu belgeyi ödeme için şart koşuyor.</param>
/// <param name="Eksik">Aranıyor ama yok veya süresi dolmuş; ödeme kaydedilemez.</param>
public record OdemeBelgesiDto(OdemeBelgesi Belge, bool Aranan, DateOnly? Tarih, bool SuresiGecti, bool Eksik);
public record OdemeKaydiDto(Guid Id, DateOnly Tarih, decimal Tutar, string? Aciklama);

/// <summary>Bir hakedişin ödeme durumu. Vade ve belge geçerliliği verilen güne göredir.</summary>
public record OdemeOzetiDto(decimal Odenecek, decimal Odenen, decimal Kalan, OdemeDurumu Durum, DateOnly? SonGun, string VadeAciklamasi, int GecikmeGunu, List<OdemeBelgesi> EksikBelgeler)
{
    public static OdemeOzetiDto Olustur(Hakedis h, OdemeKosullari kosullar, OdemeTakibi? takip, DateOnly bugun)
    {
        var odenecek = h.NetOdenecekTutar;
        var odenen = takip?.OdenenTutar ?? 0;
        var kalan = Math.Max(odenecek - odenen, 0);
        var vade = OdemeVadesi.Hesapla(h.HesapProfili.Mod, kosullar.VadeGun, TurkiyeSaati.Gun(h.OnaylanmaTarihi!.Value), takip?.FaturaTarihi, takip?.TahakkukTarihi);
        return new(odenecek, odenen, kalan, OdemeTakibi.Durum(odenecek, odenen), vade.SonGun, vade.Aciklama,
            kalan > 0 && vade.SonGun < bugun ? bugun.DayNumber - vade.SonGun.Value.DayNumber : 0,
            kalan > 0 ? (takip?.EksikBelgeler(kosullar.Belgeler, bugun) ?? kosullar.Belgeler).ToList() : []);
    }
}

public record OdemeDosyasiDto(
    HesapModu Mod, OdemeOzetiDto Ozet, string? FaturaNo, DateOnly? FaturaTarihi, DateOnly? TahakkukTarihi,
    List<OdemeBelgesiDto> Belgeler, List<OdemeKaydiDto> Odemeler);

public record OdemeSatiriDto(
    Guid HakedisId, Guid SozlesmeId, Guid ProjeId, string ProjeAdi, string SozlesmeNo, string TaseronUnvani, int DonemNo, bool Kesin, OdemeOzetiDto Ozet);

/// <param name="TeminatBakiyesi">Taşeronlardan kesilip henüz iade edilmemiş teminat.</param>
/// <param name="IadeEdilebilirTeminat">Bakiyenin iade zamanı gelmiş kısmı.</param>
public record ProjeOdemeDto(
    Guid ProjeId, string Kod, string Ad, decimal Odenecek, decimal Odenen, decimal Bekleyen, decimal Geciken, decimal TeminatBakiyesi, decimal IadeEdilebilirTeminat);

/// <summary>Firma çapında ödeme raporu: proje toplamları ve onaylı hakedişler (vadesi yakın olan önce).</summary>
public record OdemeRaporuDto(List<ProjeOdemeDto> Projeler, List<OdemeSatiriDto> Hakedisler);
