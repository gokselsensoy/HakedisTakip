import dayjs from 'dayjs'
import type { HakedisDurumu, HakedisKesintiTuru, SozlesmeDurumu, Rol } from '../api/types'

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
