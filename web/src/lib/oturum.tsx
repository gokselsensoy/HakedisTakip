import { createContext, useContext } from 'react'
import type { Kullanici, Yetki } from '../api/types'

export const OturumContext = createContext<Kullanici | null>(null)

/** Oturum açmış kullanıcı. Yalnız oturum açıldıktan sonra çizilen sayfalarda kullanılır. */
export function useKullanici(): Kullanici {
  const kullanici = useContext(OturumContext)
  if (!kullanici) throw new Error('useKullanici oturum dışında kullanıldı.')
  return kullanici
}

/** Yetkisi olmayanın düğmeleri gizlenir; asıl denetim her zaman API'dedir. */
export const useYetki = (yetki: Yetki) => useKullanici().permissions.includes(yetki)
