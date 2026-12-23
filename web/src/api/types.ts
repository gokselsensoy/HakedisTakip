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
  fiyatFarkiTeminatOrani: number
  isArtisiLimitOrani: number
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
export type Yetki =
  | 'ManageContracts'
  | 'EditPayments'
  | 'EnterQuantities'
  | 'EditDeductions'
  | 'ApprovePayments'
  | 'ApproveChanges'
  | 'RecordPayments'
  | 'AttachFiles'
  | 'ViewAudit'
  | 'ManageUsers'

export interface Kullanici {
  id: string
  fullName: string
  email: string
  role: Rol
  companyName: string
  isDemo: boolean
  permissions: Yetki[]
  companyId: string
  companies: { id: string; name: string; role: Rol }[]
}

export interface Uyeler {
  members: { userId: string; fullName: string; email: string; role: Rol }[]
  invitations: { id: string; email: string; role: Rol; expiresAt: string }[]
}

export interface DavetBilgisi {
  companyName: string
  email: string
  role: Rol
  hasAccount: boolean
}

export interface DenetimKaydi {
  sira: number
  zaman: string
  kullaniciAdi: string
  islem: string
  kayitId: string | null
  veri: string
  hash: string
}

export type OnayAsamasi = 'Saha' | 'TeknikOfis' | 'ProjeMuduru' | 'Finans'
export type OnayIslemi = 'OnayaGonderildi' | 'Onaylandi' | 'Reddedildi'
export type GirdiGrubu =
  | 'Iscilik'
  | 'Mineral'
  | 'DemirCelik'
  | 'Akaryakit'
  | 'DigerYakit'
  | 'Ahsap'
  | 'DigerMalzeme'
  | 'Makine'
export type FiyatFarkiSatirTuru = 'Kesin' | 'Gecici' | 'SonradanHesaplanan' | 'GeciciMahsubu'
export type MetrajKaynagi = 'Elle' | 'Excel' | 'Ifc'
export type EkDosyaTuru = 'Atasman' | 'Tutanak' | 'Diger'

export interface FiyatFarkiAyari {
  temelAy: Tarih
  bKatsayisi: number
  bilesenler: { grup: GirdiGrubu; endeksKodu: string; agirlik: number }[]
}

export interface IsProgramiAyi {
  ay: Tarih
  tutar: number
}

export interface Endeks {
  id: string
  kod: string
  ay: Tarih
  deger: number
}

export interface FiyatFarkiSatiri {
  tur: FiyatFarkiSatirTuru
  kaynakDonemNo: number
  planAyi: Tarih
  endeksAyi: Tarih
  isTutari: number
  dusulenAvans: number
  pn: number
  tutar: number
}

export interface OnayKaydi {
  sira: number
  islem: OnayIslemi
  asama: OnayAsamasi | null
  kullaniciAdi: string
  tarih: string
  not: string | null
}

export interface MetrajGirdisi {
  aciklama: string
  adet: number
  en: number | null
  boy: number | null
  yukseklik: number | null
  minha: boolean
  kaynak: MetrajKaynagi
  kaynakRef: string | null
}

export interface MetrajSatiri extends MetrajGirdisi {
  hakedisKalemiId: string
  sira: number
  miktar: number
}

export interface EkDosya {
  id: string
  hakedisKalemiId: string | null
  kesintiId: string | null
  tur: EkDosyaTuru
  ad: string
  boyut: number
  sha256: string
  tarih: string
}

export interface IsDegisikligiSatiri {
  pozNo: string
  tanim: string
  birim: string
  miktarFarki: number
  birimFiyat: number
  tutar: number
  yeniPoz: boolean
}

export interface IsDegisikligi {
  id: string
  no: number
  tarih: Tarih
  gerekce: string
  durum: 'Taslak' | 'Onaylandi'
  kaynakRef: string | null
  netTutar: number
  sonrakiBedel: number | null
  sonrakiArtisOrani: number | null
  limitAsiliyor: boolean
  ekTeminatTutari: number
  satirlar: IsDegisikligiSatiri[]
}

export interface KalemOnizleme {
  basliklar: string[]
  eslesme: Record<string, string | null>
  satirlar: {
    satirNo: number
    pozNo: string
    tanim: string
    birim: string
    miktar: number | null
    birimFiyat: number | null
    hata: string | null
  }[]
  hataliSatirSayisi: number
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
  vergiDairesi: string | null
  adres: string | null
  ilce: string | null
  il: string | null
}

/** Etkin firmanın fatura bilgileri. */
export interface FirmaBilgisi {
  name: string
  taxNumber: string | null
  taxOffice: string | null
  address: string | null
  district: string | null
  city: string | null
}

export type OdemeBelgesi = 'Fatura' | 'SgkBorcuYoktur' | 'VergiBorcuYoktur' | 'SgkBildirgesi' | 'UcretBordrosu'
export type OdemeDurumu = 'Bekliyor' | 'KismiOdendi' | 'Odendi' | 'OdemeYok'
export type TeminatTuru = 'Hakedis' | 'FiyatFarki'

export interface OdemeOzeti {
  odenecek: number
  odenen: number
  kalan: number
  durum: OdemeDurumu
  sonGun: Tarih | null
  vadeAciklamasi: string
  gecikmeGunu: number
  eksikBelgeler: OdemeBelgesi[]
}

export interface OdemeDosyasi {
  mod: HesapProfili['mod']
  ozet: OdemeOzeti
  faturaNo: string | null
  faturaTarihi: Tarih | null
  tahakkukTarihi: Tarih | null
  belgeler: { belge: OdemeBelgesi; aranan: boolean; tarih: Tarih | null; suresiGecti: boolean; eksik: boolean }[]
  odemeler: { id: string; tarih: Tarih; tutar: number; aciklama: string | null }[]
}

export interface OdemeRaporu {
  projeler: {
    projeId: string
    kod: string
    ad: string
    odenecek: number
    odenen: number
    bekleyen: number
    geciken: number
    teminatBakiyesi: number
    iadeEdilebilirTeminat: number
  }[]
  hakedisler: {
    hakedisId: string
    sozlesmeId: string
    projeId: string
    projeAdi: string
    sozlesmeNo: string
    taseronUnvani: string
    donemNo: number
    kesin: boolean
    ozet: OdemeOzeti
  }[]
}

export interface OdemeKosullari {
  vadeGun: number
  geciciKabulIadeOrani: number
  belgeler: OdemeBelgesi[]
}

export interface KabulTarihleri {
  geciciKabul: Tarih | null
  kesinHesapOnay: Tarih | null
  sgkIlisiksizlik: Tarih | null
  kesinKabul: Tarih | null
}

export interface Kapanis {
  odemeKosullari: OdemeKosullari
  kabulTarihleri: KabulTarihleri
  kesinHakedisAcilabilir: boolean
  kapandi: boolean
  teminatlar: { tur: TeminatTuru; kesilen: number; serbest: number; iadeEdilen: number; bakiye: number; iadeEdilebilir: number; bekleyen: string | null }[]
  iadeler: { id: string; no: number; tur: TeminatTuru; tutar: number; tarih: Tarih; aciklama: string | null }[]
}

export interface SozlesmeKalemi {
  id: string
  pozNo: string
  tanim: string
  birim: string
  miktar: number
  birimFiyat: number
  tutar: number
  ilkMiktar: number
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
  ilkSozlesmeBedeli: number
  isArtisiOrani: number
  fiyatFarki: FiyatFarkiAyari | null
  isProgrami: IsProgramiAyi[]
  onayAsamalari: OnayAsamasi[]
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
  bekleyenAsama: OnayAsamasi | null
  kesin: boolean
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
  fiyatFarkiTutari: number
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
  ilkSozlesmeBedeli: number
  guncelSozlesmeBedeli: number
  fiyatFarkiVar: boolean
  fiyatFarkiBekliyor: boolean
  fiyatFarklari: FiyatFarkiSatiri[]
  onayAsamalari: OnayAsamasi[]
  bekleyenAsama: OnayAsamasi | null
  onayKayitlari: OnayKaydi[]
  metrajSatirlari: MetrajSatiri[]
  ekDosyalar: EkDosya[]
  /** Önceki dönemlerde modelden alınmış miktarlar. */
  oncekiModelMetraji: { pozNo: string; globalId: string; miktar: number }[]
  /** Sözleşmenin son hakedişi. */
  kesin: boolean
}

// ---------------------------------------------------------------- Modelden metraj (takeoff modülü)

export type RevizyonDurumu = 'Queued' | 'Reading' | 'Ready' | 'Failed'
export type GeometriDurumu = 'NotRun' | 'Done' | 'NotConfigured' | 'Failed'
export type OlcuTemeli = 'Volume' | 'SideArea' | 'PlanArea' | 'FormworkArea' | 'Length' | 'Count' | 'RebarWeight'

export interface HazirlikKurali {
  name: string
  description: string
  applicable: number
  passed: number
  failed: string[]
}

export interface Revizyon {
  id: string
  number: number
  label: string
  fileName: string
  size: number
  sha256: string
  createdAt: string
  status: RevizyonDurumu
  error: string | null
  ifcSchema: string | null
  elementCount: number
  geometryStatus: GeometriDurumu
  geometryError: string | null
  readiness: { score: number | null; checks: HazirlikKurali[] } | null
  approval: { contractId: string; baseRevisionId: string | null; priceDate: Tarih; approvedAt: string } | null
}

export interface IfcModeli {
  id: string
  projectId: string
  projectName: string
  name: string
  revisions: Revizyon[]
}

export interface MetrajKalemi {
  pozCode: string
  basis: OlcuTemeli
  unit: string
  quantity: number
  source: 'Model' | 'Geometry' | 'Ratio'
}

export interface ModelElemani {
  globalId: string
  ifcClass: string
  predefinedType: string | null
  name: string | null
  typeName: string
  storey: string | null
  materials: string | null
  concreteClass: string | null
  layer: 'None' | 'Classification' | 'Rule' | 'Type' | 'Excluded'
  lines: MetrajKalemi[]
  issues: { kind: 'MissingQuantity' | 'UnitMismatch' | 'MissingPrice' | 'Deviation' | 'OpenGeometry' | 'LayeredVolume' | 'InconsistentQuantity'; message: string }[]
}

export interface PozToplami {
  pozCode: string
  description: string | null
  unit: string
  quantity: number
  unitPrice: number | null
  amount: number | null
}

export interface OlcuKurallari {
  name: string
  source: string | null
  isVerified: boolean
  wallOpeningThreshold: number
  deductFormworkContact: boolean
  deviationTolerancePercent: number
  rebar: { footing: number; column: number; beam: number; slab: number; wall: number; other: number }
}

export interface ModelMetraji {
  revision: Revizyon
  priceDate: Tarih
  measurementRules: OlcuKurallari
  totals: PozToplami[]
  totalAmount: number
  elements: ModelElemani[]
  unmapped: { ifcClass: string; typeName: string; count: number }[]
}

export type DegisiklikTuru = 'Added' | 'Deleted' | 'Changed' | 'Affected'
export type FarkElemani = Pick<ModelElemani, 'globalId' | 'name' | 'typeName' | 'ifcClass' | 'storey'>

export interface RevizyonFarki {
  base: Revizyon
  target: Revizyon
  priceDate: Tarih
  pozs: {
    pozCode: string
    description: string | null
    unit: string
    baseQuantity: number
    targetQuantity: number
    quantityChange: number
    unitPrice: number | null
    amountChange: number | null
  }[]
  totalAmountChange: number
  changes: { kind: DegisiklikTuru; base: FarkElemani | null; target: FarkElemani | null; differences: string[]; matchedByUser: boolean; amountChange: number }[]
  unchangedCount: number
  candidates: { base: FarkElemani; target: FarkElemani; overlap: number }[]
  decisions: { baseGlobalId: string; targetGlobalId: string; isSame: boolean }[]
}

export interface EslemeKurali {
  id: string
  ifcClass: string | null
  predefinedType: string | null
  materialContains: string | null
  concreteClass: string | null
  typeName: string | null
  pozCode: string | null
  basis: OlcuTemeli
  factor: number
}

export interface OnayliMetraj {
  revision: string
  lines: { pozCode: string; unit: string; globalId: string; element: string; storey: string | null; quantity: number }[]
}

export interface FiyatDisiUnsur {
  item: string
  minPercent: number
  maxPercent: number
  points: number
}

export interface IhaleBelgesi {
  id: string
  isOffer: boolean
  fileName: string
  size: number
  pageCount: number
  itemCount: number
  createdAt: string
}

export interface Ihale {
  id: string
  projectId: string
  projectName: string
  name: string
  registrationNo: string | null
  priceDate: Tarih
  bands: FiyatDisiUnsur[]
  contractId: string | null
  sentToContractAt: string | null
  documents: IhaleBelgesi[]
}

export type BulguOnemi = 'Error' | 'Warning' | 'Info'
export type BulguTuru = 'Schedule' | 'Catalog' | 'Tariff' | 'Clause' | 'Offer'

export interface Bulgu {
  rule: string
  severity: BulguOnemi
  category: BulguTuru
  title: string
  detail: string
  sources: { documentId: string; document: string; page: number; quote: string }[]
}

export interface CetvelKalemi {
  item: {
    page: number
    no: string | null
    pozCode: string | null
    label: string
    name: string
    unit: string
    rawQuantity: string
    quantity: number | null
    isPercent: boolean
    section: string | null
    table: number
  }
  hasTariff: boolean
  offerUnitPrice: number | null
  offerAmount: number | null
}

export interface SartnameAlani {
  documentId: string
  document: string
  field: {
    key: string
    label: string
    part: 'Specification' | 'Contract' | 'Other'
    status: 'Found' | 'Blank' | 'NotFound'
    value: string | null
    clause: string | null
    page: number | null
    quote: string | null
  }
}

export type KarsilastirmaDurumu = 'TenderLower' | 'TenderHigher' | 'OnlyModel' | 'NotComparable' | 'Match' | 'OnlyTender'

export interface KarsilastirmaSatiri {
  label: string
  name: string
  unit: string
  tenderQuantity: number | null
  modelQuantity: number | null
  difference: number | null
  differencePercent: number | null
  unitPrice: number | null
  amountDifference: number | null
  status: KarsilastirmaDurumu
  note: string | null
}

export interface ModelKarsilastirmasi {
  tolerancePercent: number
  models: { revisionId: string; model: string; revision: string; elementCount: number; unmappedCount: number; warningCount: number; hasGeometry: boolean }[]
  rows: KarsilastirmaSatiri[]
}

export interface IhaleRaporu {
  items: CetvelKalemi[]
  fields: SartnameAlani[]
  findings: Bulgu[]
  offer: {
    calculatedTotal: number
    declaredTotal: number | null
    bands: { band: FiyatDisiUnsur; itemName: string; percent: number | null; inBand: boolean }[]
  } | null
  tariffsFound: boolean
}
