import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import dayjs from 'dayjs'
import { useState } from 'react'
import { api } from './client'
import type { EslemeKurali, IfcModeli, ModelMetraji, OlcuKurallari, OlcuTemeli, OnayliMetraj, RevizyonFarki, Tarih } from './types'

/** Eşleme, ölçü kuralı veya revizyon değişince metraj ve farklar yeniden hesaplanır; hepsi bu ön ek altında tutulur. */
const KOK = ['takeoff'] as const

function useKomut<TGirdi, TSonuc>(fn: (girdi: TGirdi) => Promise<TSonuc>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries({ queryKey: KOK }) })
}

export const useModeller = () =>
  useQuery({
    queryKey: [...KOK, 'modeller'],
    queryFn: () => api<IfcModeli[]>('/takeoff/models'),
    // Okuma arka planda yapılır; bitene kadar durum izlenir.
    refetchInterval: (q) =>
      q.state.data?.some((m) => m.revisions.some((r) => r.status === 'Queued' || r.status === 'Reading')) ? 2000 : false,
  })

export const useModelOlustur = () => useKomut((g: { projectId: string; name: string }) => api<string>('/takeoff/models', { method: 'POST', body: g }))
export const useModelSil = () => useKomut((id: string) => api<void>(`/takeoff/models/${id}`, { method: 'DELETE' }))

export const useRevizyonYukle = (modelId: string) =>
  useKomut(({ label, file }: { label: string; file: File }) => {
    const form = new FormData()
    form.set('label', label)
    form.set('file', file)
    return api<string>(`/takeoff/models/${modelId}/revisions`, { method: 'POST', body: form })
  })
export const useRevizyonSil = () => useKomut((id: string) => api<void>(`/takeoff/revisions/${id}`, { method: 'DELETE' }))
export const useYenidenOku = () => useKomut((id: string) => api<void>(`/takeoff/revisions/${id}/reprocess`, { method: 'POST' }))

/**
 * Metrajın fiyat tarihi: onaylı revizyonda onaylandığı günün fiyatları, diğerlerinde bugün; kullanıcı değiştirebilir.
 * Revizyon bilgisi gelene kadar null döner ve hesap başlamaz.
 */
export function useFiyatTarihi(revizyonId: string) {
  const modeller = useModeller()
  const [secilen, setSecilen] = useState<Tarih | null>()
  const onay = modeller.data?.flatMap((m) => m.revisions).find((r) => r.id === revizyonId)?.approval
  const varsayilan = modeller.isLoading ? null : (onay?.priceDate ?? dayjs().format('YYYY-MM-DD'))
  return { tarih: secilen === undefined ? varsayilan : secilen, setTarih: setSecilen, bekleniyor: modeller.isLoading }
}

export const useMetraj = (revizyonId: string, tarih: Tarih | null) =>
  useQuery({
    queryKey: [...KOK, 'metraj', revizyonId, tarih],
    queryFn: () => api<ModelMetraji>(`/takeoff/revisions/${revizyonId}?priceDate=${tarih}`),
    enabled: !!tarih,
    placeholderData: (onceki) => onceki,
  })

export const useFark = (revizyonId: string, bazId: string | null, tarih: Tarih | null) =>
  useQuery({
    queryKey: [...KOK, 'fark', revizyonId, bazId, tarih],
    queryFn: () => api<RevizyonFarki>(`/takeoff/revisions/${revizyonId}/diff?baseId=${bazId}&priceDate=${tarih}`),
    enabled: !!bazId && !!tarih,
    placeholderData: (onceki) => onceki,
  })

export const useEslesmeKarari = () =>
  useKomut((g: { baseId: string; targetId: string; baseGlobalId: string; targetGlobalId: string; isSame: boolean | null }) =>
    api<void>('/takeoff/matches', { method: 'PUT', body: g }),
  )

export const useMetrajOnayla = (revizyonId: string) => {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (g: { contractId: string; baseRevisionId: string | null; priceDate: Tarih }) =>
      api<void>(`/takeoff/revisions/${revizyonId}/approve`, { method: 'POST', body: g }),
    onSuccess: () => Promise.all([KOK, ['is-degisiklikleri']].map((queryKey) => qc.invalidateQueries({ queryKey }))),
  })
}

export const useEslemeKurallari = () =>
  useQuery({ queryKey: [...KOK, 'kurallar'], queryFn: () => api<EslemeKurali[]>('/takeoff/mapping-rules') })
export const useKuralEkle = () => useKomut((g: Omit<EslemeKurali, 'id' | 'typeName'>) => api<string>('/takeoff/mapping-rules', { method: 'POST', body: g }))
export const useKuralSil = () => useKomut((id: string) => api<void>(`/takeoff/mapping-rules/${id}`, { method: 'DELETE' }))
export const useBaslangicKurallari = () => useKomut(() => api<number>('/takeoff/mapping-rules/starter', { method: 'POST' }))

export interface TipEslemesi {
  ifcClass: string
  typeName: string
  items: { pozCode: string; basis: OlcuTemeli; factor: number }[]
  excluded: boolean
}
export const useTipEsle = () => useKomut((g: TipEslemesi) => api<void>('/takeoff/type-mappings', { method: 'PUT', body: g }))

export const useOlcuKurallari = () =>
  useQuery({ queryKey: [...KOK, 'olcu-kurallari'], queryFn: () => api<OlcuKurallari>('/catalog/measurement-rules') })
export const useOlcuKurallariKaydet = () => useKomut((g: OlcuKurallari) => api<void>('/catalog/measurement-rules', { method: 'PUT', body: g }))

/** Sözleşmenin onaylı model metrajından bir pozun satırları; yoksa undefined. */
export const onayliMetrajGetir = (sozlesmeId: string, pozNo: string) =>
  api<OnayliMetraj | undefined>(`/takeoff/contracts/${sozlesmeId}/measurement?pozCode=${encodeURIComponent(pozNo)}`)
