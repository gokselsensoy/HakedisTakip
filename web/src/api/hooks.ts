import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from './client'
import type {
  BirimFiyat,
  FiyatListesi,
  Hakedis,
  HakedisKesintiTuru,
  HesapProfili,
  HakedisListe,
  Kullanici,
  Proje,
  Rol,
  Sayfali,
  Sozlesme,
  SozlesmeListe,
  Taseron,
  Tarih,
} from './types'

// ---------------------------------------------------------------- Sorgular

function sorguMetni(parametreler: Record<string, string | number | undefined | null>) {
  const p = new URLSearchParams()
  for (const [k, v] of Object.entries(parametreler)) if (v !== undefined && v !== null && v !== '') p.set(k, String(v))
  return p.toString()
}

export const anahtarlar = {
  oturum: ['oturum'] as const,
  katalog: ['katalog'] as const,
  projeler: ['projeler'] as const,
  taseronlar: ['taseronlar'] as const,
  sozlesmeler: ['sozlesmeler'] as const,
  sozlesme: (id: string) => ['sozlesmeler', id] as const,
  hakedisler: (sozlesmeId: string) => ['hakedisler', 'liste', sozlesmeId] as const,
  hakedis: (id: string) => ['hakedisler', id] as const,
}

export const useProjeler = (sayfa = 1, arama?: string, pageSize = 20) =>
  useQuery({
    queryKey: [...anahtarlar.projeler, sayfa, arama, pageSize],
    queryFn: () => api<Sayfali<Proje>>(`/projects?${sorguMetni({ pageNumber: sayfa, pageSize, search: arama })}`),
  })

export const useTaseronlar = (sayfa = 1, arama?: string, pageSize = 20) =>
  useQuery({
    queryKey: [...anahtarlar.taseronlar, sayfa, arama, pageSize],
    queryFn: () => api<Sayfali<Taseron>>(`/taseronlar?${sorguMetni({ pageNumber: sayfa, pageSize, arama })}`),
  })

export const useSozlesmeler = (sayfa = 1, projeId?: string | null) =>
  useQuery({
    queryKey: [...anahtarlar.sozlesmeler, sayfa, projeId],
    queryFn: () => api<Sayfali<SozlesmeListe>>(`/sozlesmeler?${sorguMetni({ pageNumber: sayfa, pageSize: 20, projeId })}`),
  })

export const useSozlesme = (id: string) =>
  useQuery({ queryKey: anahtarlar.sozlesme(id), queryFn: () => api<Sozlesme>(`/sozlesmeler/${id}`) })

export const useHakedisler = (sozlesmeId: string) =>
  useQuery({
    queryKey: anahtarlar.hakedisler(sozlesmeId),
    queryFn: () => api<Sayfali<HakedisListe>>(`/hakedisler?${sorguMetni({ sozlesmeId, pageSize: 100 })}`),
  })

export const useHakedis = (id: string) =>
  useQuery({ queryKey: anahtarlar.hakedis(id), queryFn: () => api<Hakedis>(`/hakedisler/${id}`) })

// ---------------------------------------------------------------- Komutlar

/** Başarılı komuttan sonra verilen sorguları yeniler. */
function useKomut<TGirdi, TSonuc>(fn: (girdi: TGirdi) => Promise<TSonuc>, yenilenecekler: readonly (readonly unknown[])[]) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: async () => {
      await Promise.all(yenilenecekler.map((queryKey) => qc.invalidateQueries({ queryKey })))
    },
  })
}

export interface YeniProje {
  code: string
  name: string
  location: string | null
  startDate: Tarih | null
}
export const useProjeOlustur = () =>
  useKomut((g: YeniProje) => api<string>('/projects', { method: 'POST', body: g }), [anahtarlar.projeler])

export interface YeniTaseron {
  unvan: string
  vergiNo: string
  yetkiliKisi: string | null
  telefon: string | null
  eposta: string | null
}
export const useTaseronOlustur = () =>
  useKomut((g: YeniTaseron) => api<string>('/taseronlar', { method: 'POST', body: g }), [anahtarlar.taseronlar])

export interface YeniSozlesme {
  projeId: string
  taseronId: string
  sozlesmeNo: string
  konu: string
  sozlesmeTarihi: Tarih
  profil: HesapProfili
}
export const useSozlesmeOlustur = () =>
  useKomut((g: YeniSozlesme) => api<string>('/sozlesmeler', { method: 'POST', body: g }), [anahtarlar.sozlesmeler])

export interface YeniSozlesmeKalemi {
  pozNo: string
  tanim: string
  birim: string
  miktar: number
  birimFiyat: number
}
export const useSozlesmeKalemiEkle = (sozlesmeId: string) =>
  useKomut(
    (g: YeniSozlesmeKalemi) => api<string>(`/sozlesmeler/${sozlesmeId}/kalemler`, { method: 'POST', body: g }),
    [anahtarlar.sozlesmeler],
  )

export const useSozlesmeKalemiSil = (sozlesmeId: string) =>
  useKomut(
    (kalemId: string) => api<void>(`/sozlesmeler/${sozlesmeId}/kalemler/${kalemId}`, { method: 'DELETE' }),
    [anahtarlar.sozlesmeler],
  )

export const useSozlesmeAktiflestir = (sozlesmeId: string) =>
  useKomut(() => api<void>(`/sozlesmeler/${sozlesmeId}/aktiflestir`, { method: 'POST' }), [anahtarlar.sozlesmeler])

export const useHakedisOlustur = (sozlesmeId: string) =>
  useKomut(
    (g: { donemBaslangic: Tarih; donemBitis: Tarih }) =>
      api<string>('/hakedisler', { method: 'POST', body: { sozlesmeId, ...g } }),
    [anahtarlar.hakedisler(sozlesmeId)],
  )

// Hakediş komutları hem detayı hem sözleşmedeki listeyi etkiler.
const hakedisAnahtarlari = [['hakedisler']] as const

export const useMiktarlariKaydet = (hakedisId: string) =>
  useKomut(
    (kalemler: { hakedisKalemiId: string; kumulatifMiktar: number }[]) =>
      api<void>(`/hakedisler/${hakedisId}/miktarlar`, { method: 'PUT', body: { kalemler } }),
    hakedisAnahtarlari,
  )

export const useKesintiEkle = (hakedisId: string) =>
  useKomut(
    (g: { tur: HakedisKesintiTuru; aciklama: string; tutar: number }) =>
      api<string>(`/hakedisler/${hakedisId}/kesintiler`, { method: 'POST', body: g }),
    hakedisAnahtarlari,
  )

export const useGecikmeGunuKaydet = (hakedisId: string) =>
  useKomut(
    (gun: number) => api<void>(`/hakedisler/${hakedisId}/gecikme-gunu`, { method: 'PUT', body: { gun } }),
    hakedisAnahtarlari,
  )

export const useKesintiSil = (hakedisId: string) =>
  useKomut(
    (kesintiId: string) => api<void>(`/hakedisler/${hakedisId}/kesintiler/${kesintiId}`, { method: 'DELETE' }),
    hakedisAnahtarlari,
  )

export const useOnayaGonder = (hakedisId: string) =>
  useKomut(() => api<void>(`/hakedisler/${hakedisId}/onaya-gonder`, { method: 'POST' }), hakedisAnahtarlari)

export const useOnayla = (hakedisId: string) =>
  useKomut(() => api<void>(`/hakedisler/${hakedisId}/onayla`, { method: 'POST' }), hakedisAnahtarlari)

export const useReddet = (hakedisId: string) =>
  useKomut(
    (redNotu: string) => api<void>(`/hakedisler/${hakedisId}/reddet`, { method: 'POST', body: { redNotu } }),
    hakedisAnahtarlari,
  )

// ---------------------------------------------------------------- Oturum

export const useOturum = () =>
  useQuery({ queryKey: anahtarlar.oturum, queryFn: () => api<Kullanici>('/auth/me'), staleTime: Infinity })

export const useOturumSecenekleri = () =>
  useQuery({
    queryKey: ['oturum-secenekleri'],
    queryFn: () => api<{ registrationEnabled: boolean; demoLoginEnabled: boolean }>('/auth/options'),
  })

/** Kullanıcı değişince önceki firmanın önbellekteki verisi tamamen atılır. */
function useOturumKomutu<TGirdi>(fn: (girdi: TGirdi) => Promise<void>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.resetQueries() })
}

export const useGiris = () =>
  useOturumKomutu((g: { email: string; password: string }) => api<void>('/auth/login', { method: 'POST', body: g }))

export const useKayit = () =>
  useOturumKomutu((g: { companyName: string; fullName: string; email: string; password: string }) =>
    api<void>('/auth/register', { method: 'POST', body: g }),
  )

export const useDemoGiris = () => useOturumKomutu((role: Rol) => api<void>('/auth/demo', { method: 'POST', body: { role } }))

export const useCikis = () => useOturumKomutu<void>(() => api<void>('/auth/logout', { method: 'POST' }))

// ---------------------------------------------------------------- Birim fiyat kataloğu

export const useBirimFiyatlar = (tarih: Tarih | null, arama: string, sayfa = 1, pageSize = 20, etkin = true) =>
  useQuery({
    queryKey: [...anahtarlar.katalog, 'fiyatlar', tarih, arama, sayfa, pageSize],
    queryFn: () =>
      api<Sayfali<BirimFiyat>>(`/catalog/prices?${sorguMetni({ date: tarih, search: arama, pageNumber: sayfa, pageSize })}`),
    enabled: etkin,
  })

export const useFiyatListeleri = () =>
  useQuery({ queryKey: [...anahtarlar.katalog, 'listeler'], queryFn: () => api<FiyatListesi[]>('/catalog/books') })

export const useFiyatListesiYukle = () =>
  useKomut(
    (g: { name: string; validFrom: Tarih; file: File }) => {
      const form = new FormData()
      form.set('name', g.name)
      form.set('validFrom', g.validFrom)
      form.set('file', g.file)
      return api<string>('/catalog/books', { method: 'POST', body: form })
    },
    [anahtarlar.katalog],
  )

export const useFiyatListesiSil = () =>
  useKomut((id: string) => api<void>(`/catalog/books/${id}`, { method: 'DELETE' }), [anahtarlar.katalog])
