import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from './client'
import type { FiyatDisiUnsur, Ihale, IhaleRaporu, Tarih } from './types'

/** Belge, teklif veya fiyat tarihi değişince bulgular yeniden hesaplanır; hepsi bu ön ek altında tutulur. */
const KOK = ['ihale'] as const

function useKomut<TGirdi, TSonuc>(fn: (girdi: TGirdi) => Promise<TSonuc>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries({ queryKey: KOK }) })
}

export const useIhaleler = () => useQuery({ queryKey: [...KOK, 'liste'], queryFn: () => api<Ihale[]>('/tenders') })
export const useIhaleRaporu = (id: string) =>
  useQuery({ queryKey: [...KOK, 'rapor', id], queryFn: () => api<IhaleRaporu>(`/tenders/${id}/report`) })

export interface IhaleBilgisi {
  name: string
  registrationNo: string | null
  priceDate: Tarih
}

export const useIhaleOlustur = () => useKomut((g: IhaleBilgisi & { projectId: string }) => api<string>('/tenders', { method: 'POST', body: g }))
export const useIhaleGuncelle = (id: string) =>
  useKomut((g: IhaleBilgisi & { bands: FiyatDisiUnsur[] }) => api<void>(`/tenders/${id}`, { method: 'PUT', body: g }))
export const useIhaleSil = () => useKomut((id: string) => api<void>(`/tenders/${id}`, { method: 'DELETE' }))

export const useIhaleBelgesiYukle = (id: string) =>
  useKomut(({ teklif, dosya }: { teklif: boolean; dosya: File }) => {
    const form = new FormData()
    form.set('isOffer', String(teklif))
    form.set('file', dosya)
    return api<string>(`/tenders/${id}/documents`, { method: 'POST', body: form })
  })
export const useIhaleBelgesiSil = () => useKomut((id: string) => api<void>(`/tenders/documents/${id}`, { method: 'DELETE' }))
export const useSozlesmeyeAktar = (id: string) =>
  useKomut((contractId: string) => api<void>(`/tenders/${id}/contract`, { method: 'POST', body: { contractId } }))

/** Bulgudaki sayfa, PDF'te doğrudan açılır. */
export const belgeAdresi = (belgeId: string, sayfa?: number) => `/api/tenders/documents/${belgeId}/file${sayfa ? `#page=${sayfa}` : ''}`
