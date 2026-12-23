import dayjs from 'dayjs'
import type { EkDosyaTuru, FiyatFarkiSatirTuru, GirdiGrubu, HakedisDurumu, HakedisKesintiTuru, OdemeBelgesi, OdemeDurumu, OnayAsamasi, OnayIslemi, SozlesmeDurumu, Rol, TeminatTuru } from '../api/types'

const para = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
const sayi = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 })
const yuzdeFmt = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 })

export const formatPara = (deger: number) => para.format(deger)
export const formatMiktar = (deger: number) => sayi.format(deger)
/** 0.2 -> "%20" */
export const formatOran = (oran: number) => `%${yuzdeFmt.format(oran * 100)}`
/** 78.75 -> "%78,75" */
export const formatYuzde = (yuzde: number) => `%${yuzdeFmt.format(yuzde)}`
export const formatTarih = (tarih: string | null | undefined) => (tarih ? dayjs(tarih).format('DD.MM.YYYY') : '—')

/**
 * Domain'deki ParaHesabi.Yuvarla ile aynı: 2 hane, yarımlar sıfırdan uzağa. Sadece ekrandaki
 * anlık önizleme için; kaydedilen tutarlar her zaman sunucuda (decimal ile) hesaplanır.
 * toPrecision, 2.345 * 100 = 234.49999... gibi kayan nokta hatalarını temizler.
 */
export const yuvarla = (deger: number) =>
  (Math.sign(deger) * Math.round(Number((Math.abs(deger) * 100).toPrecision(15)))) / 100

export const hakedisDurumEtiketi: Record<HakedisDurumu, string> = {
  Taslak: 'Taslak',
  Onayda: 'Onay bekliyor',
  Onaylandi: 'Onaylandı',
}

export const sozlesmeDurumEtiketi: Record<SozlesmeDurumu, string> = {
  Taslak: 'Taslak',
  Aktif: 'Aktif',
}

export const kesintiTuruEtiketi: Record<HakedisKesintiTuru, string> = {
  Ceza: 'Ceza',
  MalzemeMahsubu: 'Malzeme mahsubu',
  AvansMahsubu: 'Avans mahsubu',
  GiderMahsubu: 'Gider mahsubu',
  SgkBorcuMahsubu: 'SGK borcu mahsubu',
  VergiBorcuMahsubu: 'Vergi borcu mahsubu',
  Diger: 'Diğer',
}

export const rolEtiketi: Record<Rol, string> = {
  Admin: 'Yönetici',
  ProjectManager: 'Proje müdürü',
  TechnicalOffice: 'Teknik ofis',
  Site: 'Şantiye',
  Finance: 'Finans',
}

export const formatAy = (tarih: string) => dayjs(tarih).format('MM.YYYY')
export const formatZaman = (tarih: string) => dayjs(tarih).format('DD.MM.YYYY HH:mm')
export const formatBoyut = (bayt: number) =>
  bayt < 1024 * 1024 ? `${Math.max(1, Math.round(bayt / 1024))} KB` : `${yuzdeFmt.format(bayt / 1024 / 1024)} MB`

export const asamaEtiketi: Record<OnayAsamasi, string> = {
  Saha: 'Saha',
  TeknikOfis: 'Teknik ofis',
  ProjeMuduru: 'Proje müdürü',
  Finans: 'Finans',
}

/** Bir rolün onaylayabildiği aşama; yönetici hepsini onaylar. Asıl denetim API'dedir. */
export const rolunAsamasi: Partial<Record<Rol, OnayAsamasi>> = {
  Site: 'Saha',
  TechnicalOffice: 'TeknikOfis',
  ProjectManager: 'ProjeMuduru',
  Finance: 'Finans',
}

export const onayIslemiEtiketi: Record<OnayIslemi, string> = {
  OnayaGonderildi: 'Onaya gönderildi',
  Onaylandi: 'Onaylandı',
  Reddedildi: 'Reddedildi',
}

/** Fiyat farkı formülündeki sıra ve sembol (Esaslar md. 5/2). */
export const girdiGruplari: { grup: GirdiGrubu; sembol: string; etiket: string; varsayilanEndeks: string }[] = [
  { grup: 'Iscilik', sembol: 'a', etiket: 'İşçilik', varsayilanEndeks: 'TUFE' },
  { grup: 'Mineral', sembol: 'b1', etiket: 'Metalik olmayan mineral (çimento, beton)', varsayilanEndeks: 'YIUFE-23' },
  { grup: 'DemirCelik', sembol: 'b2', etiket: 'Demir ve çelik', varsayilanEndeks: 'YIUFE-24' },
  { grup: 'Akaryakit', sembol: 'b3', etiket: 'Akaryakıt', varsayilanEndeks: 'AKARYAKIT' },
  { grup: 'DigerYakit', sembol: 'b4', etiket: 'Diğer katı ve sıvı yakıt', varsayilanEndeks: 'YIUFE-19' },
  { grup: 'Ahsap', sembol: 'b5', etiket: 'Ağaç ürünleri', varsayilanEndeks: 'YIUFE-16' },
  { grup: 'DigerMalzeme', sembol: 'b6', etiket: 'Diğer malzemeler', varsayilanEndeks: 'YIUFE' },
  { grup: 'Makine', sembol: 'c', etiket: 'Makine ve ekipman', varsayilanEndeks: 'YIUFE-28' },
]

export const fiyatFarkiTuruEtiketi: Record<FiyatFarkiSatirTuru, string> = {
  Kesin: 'Bu dönem',
  Gecici: 'Bu dönem (geçici endeks)',
  SonradanHesaplanan: 'Önceki dönem farkı',
  GeciciMahsubu: 'Geçici fark mahsubu',
}

export const ekDosyaTuruEtiketi: Record<EkDosyaTuru, string> = {
  Atasman: 'Ataşman',
  Tutanak: 'Tutanak / fatura',
  Diger: 'Diğer',
}

export const odemeBelgesiEtiketi: Record<OdemeBelgesi, string> = {
  Fatura: 'Fatura',
  SgkBorcuYoktur: 'SGK borcu yoktur yazısı',
  VergiBorcuYoktur: 'Vergi borcu yoktur yazısı',
  SgkBildirgesi: 'SGK hizmet bildirgesi',
  UcretBordrosu: 'Ücret bordrosu ve dekontu',
}

export const odemeDurumuEtiketi: Record<OdemeDurumu, string> = {
  Bekliyor: 'Ödeme bekliyor',
  KismiOdendi: 'Kısmen ödendi',
  Odendi: 'Ödendi',
  OdemeYok: 'Ödeme yok',
}

export const teminatTuruEtiketi: Record<TeminatTuru, string> = {
  Hakedis: 'Hakediş teminatı',
  FiyatFarki: 'Fiyat farkı teminatı',
}

/** Denetim kaydındaki komut adlarının ekrandaki karşılığı. */
export const islemEtiketi: Record<string, string> = {
  CreateTaseron: 'Taşeron eklendi',
  CreateSozlesme: 'Sözleşme oluşturuldu',
  AddSozlesmeKalemi: 'Sözleşme kalemi eklendi',
  EkleSozlesmeKalemleri: 'Kalemler dosyadan eklendi',
  RemoveSozlesmeKalemi: 'Sözleşme kalemi silindi',
  BelirleFiyatFarki: 'Fiyat farkı ayarı değişti',
  BelirleIsProgrami: 'İş programı değişti',
  BelirleOnayAsamalari: 'Onay aşamaları değişti',
  AktiflestirSozlesme: 'Sözleşme aktifleştirildi',
  CreateHakedis: 'Hakediş açıldı',
  GirKumulatifMiktarlar: 'Miktarlar girildi',
  KaydetMetraj: 'Metraj kaydedildi',
  GirGecikmeGunu: 'Gecikme günü girildi',
  AddHakedisKesintisi: 'Kesinti eklendi',
  RemoveHakedisKesintisi: 'Kesinti silindi',
  HesaplaFiyatFarki: 'Fiyat farkı hesaplandı',
  EkleEkDosya: 'Dosya eklendi',
  SilEkDosya: 'Dosya silindi',
  OnayaGonderHakedis: 'Hakediş onaya gönderildi',
  OnaylaHakedis: 'Hakediş onaylandı',
  ReddetHakedis: 'Hakediş reddedildi',
  CreateIsDegisikligi: 'İş değişikliği açıldı',
  GuncelleIsDegisikligi: 'İş değişikliği düzenlendi',
  OnaylaIsDegisikligi: 'İş değişikliği onaylandı',
  SilIsDegisikligi: 'İş değişikliği silindi',
  KaydetEndeksler: 'Endeks kaydedildi',
  SilEndeks: 'Endeks silindi',
  GuncelleTaseron: 'Taşeron bilgisi değişti',
  KaydetOdemeBelgeleri: 'Ödeme belgeleri kaydedildi',
  EkleOdeme: 'Ödeme kaydedildi',
  SilOdeme: 'Ödeme kaydı silindi',
  BelirleOdemeKosullari: 'Ödeme koşulları değişti',
  BelirleKabulTarihleri: 'Kabul tarihleri değişti',
  EkleTeminatIadesi: 'Teminat iadesi kaydedildi',
  SilTeminatIadesi: 'Teminat iadesi silindi',
}
