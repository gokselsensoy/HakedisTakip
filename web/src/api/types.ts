// Backend DTO'larının TypeScript karşılıkları. Enum'lar API'den metin olarak gelir.

export type SozlesmeDurumu = 'Taslak' | 'Aktif'
export type HakedisDurumu = 'Taslak' | 'Onayda' | 'Onaylandi'
export type HakedisKesintiTuru =
  | 'Ceza'
  | 'MalzemeMahsubu'
  | 'AvansMahsubu'
  | 'GiderMahsubu'
  | 'SgkBorcuMahsubu'
  | 'VergiBorcuMahsubu'
  | 'Diger'
export type HesapModu = 'Ozel' | 'Kamu'
export type AliciTuru = 'BelirlenmisAlici' | 'DigerKdvMukellefi'
export type IcmalSatirTuru = 'Tutar' | 'AraToplam' | 'Kesinti' | 'Bilgi' | 'Sonuc'

/** Sözleşmenin hakediş hesap kuralları. Oranlar ondalık: %5 => 0.05 */
export interface HesapProfili {
  mod: HesapModu
  kdvOrani: number
  aliciTuru: AliciTuru
  kdvTevkifatOrani: number
  tevkifatKodu: string | null
  tevkifatEsigiKdvDahil: number
  stopajOrani: number
  damgaVergisiOrani: number
  teminatOrani: number
  avansTutari: number
  avansMahsupKatsayisi: number
  gunlukGecikmeCezasiOrani: number
  gecikmeCezasiTavanOrani: number
}
export type RaporFormati = 'Excel' | 'Pdf'

/** "YYYY-MM-DD" (backend'deki DateOnly) */
export type Tarih = string

export interface Sayfali<T> {
  items: T[]
  pageNumber: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasPreviousPage: boolean
  hasNextPage: boolean
}

export interface Proje {
  id: string
  code: string
  name: string
  location: string | null
  startDate: Tarih | null
}

export type Rol = 'Admin' | 'ProjectManager' | 'TechnicalOffice' | 'Site' | 'Finance'
export type Yetki = 'ManageContracts' | 'EditPayments' | 'EnterQuantities' | 'EditDeductions' | 'ApprovePayments'

export interface Kullanici {
  id: string
  fullName: string
  email: string
  role: Rol
  companyName: string
  isDemo: boolean
  permissions: Yetki[]
}

export interface FiyatListesi {
  id: string
  name: string
  validFrom: Tarih
  itemCount: number
}

export interface BirimFiyat {
  pozCode: string
  description: string
  unit: string
  unitPrice: number
  bookName: string
  validFrom: Tarih
}

export interface Taseron {
  id: string
  unvan: string
  vergiNo: string
  yetkiliKisi: string | null
  telefon: string | null
  eposta: string | null
}

export interface SozlesmeKalemi {
  id: string
  pozNo: string
  tanim: string
  birim: string
  miktar: number
  birimFiyat: number
  tutar: number
}

export interface SozlesmeListe {
  id: string
  projeId: string
  sozlesmeNo: string
  konu: string
  taseronUnvani: string
  sozlesmeTarihi: Tarih
  durum: SozlesmeDurumu
  sozlesmeBedeli: number
}

export interface Sozlesme {
  id: string
  projeId: string
  taseronId: string
  taseronUnvani: string
  sozlesmeNo: string
  konu: string
  sozlesmeTarihi: Tarih
  durum: SozlesmeDurumu
  profil: HesapProfili
  sozlesmeBedeli: number
  kalemler: SozlesmeKalemi[]
}

export interface HakedisListe {
  id: string
  sozlesmeId: string
  donemNo: number
  donemBaslangic: Tarih
  donemBitis: Tarih
  durum: HakedisDurumu
  buDonemIsTutari: number
  netOdenecekTutar: number
  onaylanmaTarihi: string | null
}

export interface HakedisKalemi {
  id: string
  sozlesmeKalemiId: string
  pozNo: string
  tanim: string
  birim: string
  birimFiyat: number
  sozlesmeMiktari: number
  oncekiKumulatifMiktar: number
  buDonemMiktari: number
  kumulatifMiktar: number
  oncekiTutar: number
  buDonemTutari: number
  kumulatifTutar: number
  gerceklesmeYuzdesi: number
}

export interface HakedisKesintisi {
  id: string
  tur: HakedisKesintiTuru
  aciklama: string
  tutar: number
}

export interface IcmalSatiri {
  kod: string
  aciklama: string
  tutar: number
  tur: IcmalSatirTuru
}

/** Hakediş icmali; satırlar backend'deki hesap motorundan gelir, ekranda yeniden hesaplanmaz. */
export interface HakedisIcmali {
  kumulatifIsTutari: number
  oncekiIsTutari: number
  buDonemIsTutari: number
  kdvTutari: number
  tahakkukTutari: number
  tevkifatUygulandi: boolean
  tevkifEdilenKdv: number
  stopajTutari: number
  damgaVergisi: number
  teminatKesintisi: number
  avansMahsubu: number
  avansKalanBakiye: number
  gecikmeCezasi: number
  toplamKesinti: number
  netOdenecekTutar: number
  satirlar: IcmalSatiri[]
  uyarilar: string[]
}

export interface Hakedis {
  id: string
  sozlesmeId: string
  donemNo: number
  donemBaslangic: Tarih
  donemBitis: Tarih
  durum: HakedisDurumu
  onaylanmaTarihi: string | null
  redNotu: string | null
  oncekiGecikmeGunu: number
  gecikmeGunu: number
  profil: HesapProfili
  icmal: HakedisIcmali
  kalemler: HakedisKalemi[]
  kesintiler: HakedisKesintisi[]
}
