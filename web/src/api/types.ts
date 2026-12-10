// Backend DTO'larının TypeScript karşılıkları. Enum'lar API'den metin olarak gelir.

export type SozlesmeDurumu = 'Taslak' | 'Aktif'
export type HakedisDurumu = 'Taslak' | 'Onayda' | 'Onaylandi'
export type HakedisKesintiTuru = 'Ceza' | 'MalzemeMahsubu' | 'AvansMahsubu' | 'GiderMahsubu' | 'Diger'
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
  kod: string
  ad: string
  konum: string | null
  baslangicTarihi: Tarih | null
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
  teminatOrani: number
  kdvOrani: number
  kdvTevkifatOrani: number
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

export interface HakedisOzeti {
  kumulatifIsTutari: number
  buDonemIsTutari: number
  kdvOrani: number
  kdvTutari: number
  kdvTevkifatOrani: number
  kdvTevkifatTutari: number
  teminatOrani: number
  teminatKesintisi: number
  digerKesintilerToplami: number
  netOdenecekTutar: number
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
  ozet: HakedisOzeti
  kalemler: HakedisKalemi[]
  kesintiler: HakedisKesintisi[]
}
