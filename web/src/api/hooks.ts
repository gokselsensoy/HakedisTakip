import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from './client'
import type {
  BirimFiyat,
  DavetBilgisi,
  DenetimKaydi,
  EkDosyaTuru,
  Endeks,
  FirmaBilgisi,
  FiyatFarkiAyari,
  FiyatListesi,
  Hakedis,
  HakedisKesintiTuru,
  HesapProfili,
  HakedisListe,
  IsDegisikligi,
  IsProgramiAyi,
  KabulTarihleri,
  KalemOnizleme,
  Kapanis,
  Kullanici,
  MetrajGirdisi,
  OdemeBelgesi,
  OdemeDosyasi,
  OdemeKosullari,
  OdemeRaporu,
  OnayAsamasi,
  Proje,
  Rol,
  Sayfali,
  Sozlesme,
  SozlesmeListe,
  Taseron,
  Tarih,
  TeminatTuru,
  Uyeler,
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
  isDegisiklikleri: (sozlesmeId: string) => ['is-degisiklikleri', sozlesmeId] as const,
  endeksler: ['endeksler'] as const,
  uyeler: ['uyeler'] as const,
  denetim: ['denetim'] as const,
  firma: ['firma'] as const,
  odemeler: ['odemeler'] as const,
  kapanis: ['kapanis'] as const,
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

export type TaseronGuncelleme = Omit<Taseron, 'id' | 'vergiNo'>
export const useTaseronGuncelle = (id: string) =>
  useKomut(
    (g: TaseronGuncelleme) => api<void>(`/taseronlar/${id}`, { method: 'PUT', body: g }),
    [anahtarlar.taseronlar, anahtarlar.sozlesmeler, anahtarlar.odemeler],
  )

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
    (g: { donemBaslangic: Tarih; donemBitis: Tarih; kesin: boolean }) =>
      api<string>('/hakedisler', { method: 'POST', body: { sozlesmeId, ...g } }),
    [anahtarlar.hakedisler(sozlesmeId)],
  )

// Hakediş komutları detayı, sözleşmedeki listeyi, ödeme raporunu ve teminat bakiyesini etkiler.
const hakedisAnahtarlari = [['hakedisler'], anahtarlar.odemeler, anahtarlar.kapanis] as const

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

// ---------------------------------------------------------------- Ödeme ve kapanış

export const useOdemeRaporu = () => useQuery({ queryKey: anahtarlar.odemeler, queryFn: () => api<OdemeRaporu>('/odemeler') })

export const useOdemeDosyasi = (hakedisId: string) =>
  useQuery({ queryKey: [...anahtarlar.hakedis(hakedisId), 'odeme'], queryFn: () => api<OdemeDosyasi>(`/hakedisler/${hakedisId}/odeme`) })

export const useOdemeBelgeleriKaydet = (hakedisId: string) =>
  useKomut(
    (g: { faturaNo: string | null; faturaTarihi: Tarih | null; tahakkukTarihi: Tarih | null; belgeler: { belge: OdemeBelgesi; tarih: Tarih }[] }) =>
      api<void>(`/hakedisler/${hakedisId}/odeme/belgeler`, { method: 'PUT', body: g }),
    hakedisAnahtarlari,
  )

export const useOdemeEkle = (hakedisId: string) =>
  useKomut(
    (g: { tarih: Tarih; tutar: number; aciklama: string | null }) => api<string>(`/hakedisler/${hakedisId}/odeme/kayitlar`, { method: 'POST', body: g }),
    hakedisAnahtarlari,
  )

export const useOdemeSil = (hakedisId: string) =>
  useKomut((id: string) => api<void>(`/hakedisler/${hakedisId}/odeme/kayitlar/${id}`, { method: 'DELETE' }), hakedisAnahtarlari)

export const useKapanis = (sozlesmeId: string) =>
  useQuery({ queryKey: [...anahtarlar.kapanis, sozlesmeId], queryFn: () => api<Kapanis>(`/sozlesmeler/${sozlesmeId}/kapanis`) })

export const useOdemeKosullariKaydet = (sozlesmeId: string) =>
  useKomut((g: OdemeKosullari) => api<void>(`/sozlesmeler/${sozlesmeId}/odeme-kosullari`, { method: 'PUT', body: g }), hakedisAnahtarlari)

export const useKabulTarihleriKaydet = (sozlesmeId: string) =>
  useKomut((g: KabulTarihleri) => api<void>(`/sozlesmeler/${sozlesmeId}/kabul-tarihleri`, { method: 'PUT', body: g }), hakedisAnahtarlari)

export const useTeminatIadesiEkle = (sozlesmeId: string) =>
  useKomut(
    (g: { tur: TeminatTuru; tutar: number; tarih: Tarih; aciklama: string | null }) =>
      api<string>(`/sozlesmeler/${sozlesmeId}/teminat-iadeleri`, { method: 'POST', body: g }),
    hakedisAnahtarlari,
  )

export const useTeminatIadesiSil = (sozlesmeId: string) =>
  useKomut((id: string) => api<void>(`/sozlesmeler/${sozlesmeId}/teminat-iadeleri/${id}`, { method: 'DELETE' }), hakedisAnahtarlari)

export const useFirma = () => useQuery({ queryKey: anahtarlar.firma, queryFn: () => api<FirmaBilgisi>('/company') })

export const useFirmaKaydet = () =>
  useKomut((g: Omit<FirmaBilgisi, 'name'>) => api<void>('/company', { method: 'PUT', body: g }), [anahtarlar.firma])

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

// ---------------------------------------------------------------- Sözleşme ayarları ve iş değişiklikleri

export const useFiyatFarkiKaydet = (sozlesmeId: string) =>
  useKomut(
    (ayar: FiyatFarkiAyari | null) =>
      ayar
        ? api<void>(`/sozlesmeler/${sozlesmeId}/fiyat-farki`, { method: 'PUT', body: ayar })
        : api<void>(`/sozlesmeler/${sozlesmeId}/fiyat-farki`, { method: 'DELETE' }),
    [anahtarlar.sozlesmeler],
  )

export const useIsProgramiKaydet = (sozlesmeId: string) =>
  useKomut(
    (aylar: IsProgramiAyi[]) => api<void>(`/sozlesmeler/${sozlesmeId}/is-programi`, { method: 'PUT', body: aylar }),
    [anahtarlar.sozlesmeler],
  )

export const useOnayAsamalariKaydet = (sozlesmeId: string) =>
  useKomut(
    (asamalar: OnayAsamasi[]) => api<void>(`/sozlesmeler/${sozlesmeId}/onay-asamalari`, { method: 'PUT', body: asamalar }),
    [anahtarlar.sozlesmeler],
  )

export const useKalemDosyasiOnizle = (sozlesmeId: string) =>
  useMutation({
    mutationFn: (g: { file: File; eslesme: Record<string, string | null> }) => {
      const form = new FormData()
      form.set('file', g.file)
      for (const [alan, sutun] of Object.entries(g.eslesme)) if (sutun) form.set(alan, sutun)
      return api<KalemOnizleme>(`/sozlesmeler/${sozlesmeId}/kalem-dosyasi`, { method: 'POST', body: form })
    },
  })

export const useKalemleriTopluEkle = (sozlesmeId: string) =>
  useKomut(
    (kalemler: YeniSozlesmeKalemi[]) => api<number>(`/sozlesmeler/${sozlesmeId}/kalemler/toplu`, { method: 'POST', body: kalemler }),
    [anahtarlar.sozlesmeler],
  )

/** @param beklenen Arka planda oluşacak taslağın kaynağı; görünene kadar (en çok iki dakika) liste yenilenir. */
export const useIsDegisiklikleri = (sozlesmeId: string, beklenen?: string) =>
  useQuery({
    queryKey: anahtarlar.isDegisiklikleri(sozlesmeId),
    queryFn: () => api<IsDegisikligi[]>(`/sozlesmeler/${sozlesmeId}/is-degisiklikleri`),
    refetchInterval: ({ state }) =>
      beklenen && state.dataUpdateCount < 40 && !state.data?.some((d) => d.kaynakRef === beklenen) ? 3000 : false,
  })

export interface IsDegisikligiSatirGirdisi {
  pozNo: string
  tanim: string | null
  birim: string | null
  miktarFarki: number
  birimFiyat: number | null
}

// Onaylanan değişiklik sözleşme bedelini, hakediş miktarlarını ve listeyi birlikte etkiler.
const degisiklikAnahtarlari = [['is-degisiklikleri'], anahtarlar.sozlesmeler, ['hakedisler']] as const

/** id verilirse var olan taslağın satırları değişir, verilmezse yeni taslak açılır. */
export const useIsDegisikligiKaydet = (sozlesmeId: string) =>
  useKomut(
    (g: { id?: string; tarih: Tarih; gerekce: string; satirlar: IsDegisikligiSatirGirdisi[] }) =>
      g.id
        ? api<string | void>(`/is-degisiklikleri/${g.id}/satirlar`, { method: 'PUT', body: g.satirlar })
        : api<string | void>(`/sozlesmeler/${sozlesmeId}/is-degisiklikleri`, {
            method: 'POST',
            body: { tarih: g.tarih, gerekce: g.gerekce, satirlar: g.satirlar },
          }),
    degisiklikAnahtarlari,
  )

export const useIsDegisikligiOnayla = () =>
  useKomut((id: string) => api<void>(`/is-degisiklikleri/${id}/onayla`, { method: 'POST' }), degisiklikAnahtarlari)

export const useIsDegisikligiSil = () =>
  useKomut((id: string) => api<void>(`/is-degisiklikleri/${id}`, { method: 'DELETE' }), degisiklikAnahtarlari)

// ---------------------------------------------------------------- Metraj, ek dosya, fiyat farkı

export const useMetrajKaydet = (hakedisId: string) =>
  useKomut(
    (g: { kalemId: string; satirlar: MetrajGirdisi[] }) =>
      api<void>(`/hakedisler/${hakedisId}/kalemler/${g.kalemId}/metraj`, { method: 'PUT', body: g.satirlar }),
    hakedisAnahtarlari,
  )

export const useMetrajDosyasiOku = (hakedisId: string) =>
  useMutation({
    mutationFn: (file: File) => {
      const form = new FormData()
      form.set('file', file)
      return api<MetrajGirdisi[]>(`/hakedisler/${hakedisId}/metraj-dosyasi`, { method: 'POST', body: form })
    },
  })

export const useFiyatFarkiHesapla = (hakedisId: string) =>
  useKomut(() => api<void>(`/hakedisler/${hakedisId}/fiyat-farki`, { method: 'POST' }), hakedisAnahtarlari)

export const useEkDosyaYukle = (hakedisId: string) =>
  useKomut((g: { file: File; tur: EkDosyaTuru; kalemId: string | null; kesintiId: string | null }) => {
    const form = new FormData()
    form.set('file', g.file)
    form.set('tur', g.tur)
    if (g.kalemId) form.set('kalemId', g.kalemId)
    if (g.kesintiId) form.set('kesintiId', g.kesintiId)
    return api<string>(`/hakedisler/${hakedisId}/dosyalar`, { method: 'POST', body: form })
  }, hakedisAnahtarlari)

export const useEkDosyaSil = (hakedisId: string) =>
  useKomut((id: string) => api<void>(`/hakedisler/${hakedisId}/dosyalar/${id}`, { method: 'DELETE' }), hakedisAnahtarlari)

export const useEndeksler = () => useQuery({ queryKey: anahtarlar.endeksler, queryFn: () => api<Endeks[]>('/endeksler') })

export const useEndeksKaydet = () =>
  useKomut((satirlar: { kod: string; ay: Tarih; deger: number }[]) => api<number>('/endeksler', { method: 'PUT', body: satirlar }), [
    anahtarlar.endeksler,
  ])

export const useEndeksYukle = () =>
  useKomut(
    (file: File) => {
      const form = new FormData()
      form.set('file', file)
      return api<number>('/endeksler/dosya', { method: 'POST', body: form })
    },
    [anahtarlar.endeksler],
  )

export const useEndeksSil = () => useKomut((id: string) => api<void>(`/endeksler/${id}`, { method: 'DELETE' }), [anahtarlar.endeksler])

// ---------------------------------------------------------------- Kullanıcılar ve denetim

export const useUyeler = () => useQuery({ queryKey: anahtarlar.uyeler, queryFn: () => api<Uyeler>('/members') })

export const useDavetEt = () =>
  useKomut(
    (g: { email: string; role: Rol }) => api<{ id: string; token: string; expiresAt: string }>('/members/invitations', { method: 'POST', body: g }),
    [anahtarlar.uyeler],
  )

export const useDavetIptal = () =>
  useKomut((id: string) => api<void>(`/members/invitations/${id}`, { method: 'DELETE' }), [anahtarlar.uyeler])

export const useRolDegistir = () =>
  useKomut((g: { userId: string; role: Rol }) => api<void>(`/members/${g.userId}/role`, { method: 'PUT', body: { role: g.role } }), [
    anahtarlar.uyeler,
  ])

export const useUyeCikar = () => useKomut((userId: string) => api<void>(`/members/${userId}`, { method: 'DELETE' }), [anahtarlar.uyeler])

export const useFirmaDegistir = () =>
  useOturumKomutu((companyId: string) => api<void>('/auth/switch-company', { method: 'POST', body: { companyId } }))

export const useDavetBilgisi = (token: string) =>
  useQuery({
    queryKey: ['davet', token],
    queryFn: () => api<DavetBilgisi>('/auth/invitation/inspect', { method: 'POST', body: { token } }),
    enabled: !!token,
    retry: false,
  })

export const useDavetKabul = () =>
  useOturumKomutu((g: { token: string; fullName: string | null; password: string }) =>
    api<void>('/auth/invitation/accept', { method: 'POST', body: g }),
  )

export const useDenetim = (sayfa: number) =>
  useQuery({
    queryKey: [...anahtarlar.denetim, sayfa],
    queryFn: () => api<Sayfali<DenetimKaydi>>(`/denetim?${sorguMetni({ pageNumber: sayfa, pageSize: 25 })}`),
  })

export const useDenetimDogrula = () =>
  useMutation({
    mutationFn: () => api<{ gecerli: boolean; kayitSayisi: number; ilkBozukSira: number | null }>('/denetim/dogrula'),
  })
