import type { DegisiklikTuru, GeometriDurumu, MetrajKalemi, ModelElemani, OlcuTemeli, RevizyonDurumu } from '../api/types'

export const olcuTemeliEtiketi: Record<OlcuTemeli, string> = {
  Volume: 'Hacim (m³)',
  SideArea: 'Duvar yüzeyi (m²)',
  PlanArea: 'Plan alanı (m²)',
  FormworkArea: 'Kalıp alanı (m²)',
  Length: 'Uzunluk (m)',
  Count: 'Adet',
  RebarWeight: 'Donatı, orandan (ton)',
}
export const olcuTemelleri = Object.entries(olcuTemeliEtiketi).map(([value, label]) => ({ value: value as OlcuTemeli, label }))

const sinifAdlari: Record<string, string> = {
  IfcFooting: 'Temel',
  IfcColumn: 'Kolon',
  IfcBeam: 'Kiriş',
  IfcSlab: 'Döşeme',
  IfcWall: 'Duvar',
  IfcCurtainWall: 'Giydirme cephe',
  IfcWindow: 'Pencere',
  IfcDoor: 'Kapı',
  IfcStair: 'Merdiven',
  IfcStairFlight: 'Merdiven kolu',
  IfcRamp: 'Rampa',
  IfcRoof: 'Çatı',
  IfcCovering: 'Kaplama',
  IfcRailing: 'Korkuluk',
  IfcPile: 'Kazık',
  IfcMember: 'Çubuk eleman',
  IfcPlate: 'Levha',
  IfcFurniture: 'Mobilya',
  IfcFurnishingElement: 'Mobilya',
  IfcElementAssembly: 'Montaj grubu',
  IfcBuildingElementProxy: 'Sınıfsız eleman',
}
export const sinifAdi = (ifcClass: string) => sinifAdlari[ifcClass] ?? ifcClass.replace(/^Ifc/, '')
export const siniflar = Object.keys(sinifAdlari).map((value) => ({ value, label: `${sinifAdlari[value]} (${value})` }))

export const revizyonDurumEtiketi: Record<RevizyonDurumu, string> = { Queued: 'Sırada', Reading: 'Okunuyor', Ready: 'Hazır', Failed: 'Okunamadı' }

export const geometriNotu: Record<GeometriDurumu, string | null> = {
  NotRun: null,
  Done: null,
  NotConfigured: 'Geometri servisi kurulu değil: kalıp alanı ve çapraz kontrol yok, miktarlar yalnız modelde yazılı değerlerden gelir.',
  Failed: 'Geometri hesaplanamadı: kalıp alanı ve çapraz kontrol yok. “Yeniden oku” ile tekrar deneyin.',
}

export const kaynakEtiketi: Record<MetrajKalemi['source'], string> = { Model: 'modelden', Geometry: 'geometriden', Ratio: 'orandan' }

export const katmanEtiketi: Record<ModelElemani['layer'], string> = {
  None: 'Eşlenmedi',
  Classification: 'Sınıflandırma kodu',
  Rule: 'Genel kural',
  Type: 'Tip eşlemesi',
  Excluded: 'Metraja girmez',
}

/** Renkler roadmap'teki anlamlarla: eklenen yeşil, silinen kırmızı/hayalet, değişen turuncu. */
export const BCF_ACIKLAMASI = 'Elemanları seçili açan not dosyası (BCF 2.1). Fiyat ve tutar içermez.'

export const degisiklikGorunumu: Record<DegisiklikTuru, { etiket: string; renk: string; opaklik?: number }> = {
  Added: { etiket: 'Eklendi', renk: '#3b8c1e' },
  Deleted: { etiket: 'Silindi', renk: '#c0392b', opaklik: 0.45 },
  Changed: { etiket: 'Değişti', renk: '#e07b00' },
  Affected: { etiket: 'Komşudan etkilendi', renk: '#d9b94a' },
}
