import '@mantine/core/styles.css'
import '@mantine/dates/styles.css'
import '@mantine/notifications/styles.css'
import 'dayjs/locale/tr'
import '@fontsource-variable/inter'
import '@fontsource-variable/manrope'
import './styles/tema.css'

import { MantineProvider } from '@mantine/core'
import { DatesProvider } from '@mantine/dates'
import { ModalsProvider } from '@mantine/modals'
import { Notifications } from '@mantine/notifications'
import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'
import dayjs from 'dayjs'
import customParseFormat from 'dayjs/plugin/customParseFormat'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { ApiError } from './api/client'
import { anahtarlar } from './api/hooks'
import App from './App'
import { hataBildir } from './lib/bildirim'
import { tema } from './tema'

// Tarih alanlarına elle "15.02.2026" gibi yazılabilmesi için gerekli.
dayjs.extend(customParseFormat)
dayjs.locale('tr')

/** Oturum süresi dolduysa kullanıcı sorgusu yenilenir; o da 401 alınca giriş ekranı açılır. */
const oturumDustuyseYenile = (hata: unknown, anahtar?: readonly unknown[]) => {
  if (hata instanceof ApiError && hata.status === 401 && anahtar?.[0] !== anahtarlar.oturum[0])
    void queryClient.resetQueries({ queryKey: anahtarlar.oturum })
}

const queryClient: QueryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // 4xx tekrar denemekle düzelmez.
      retry: (sayi, hata) => sayi < 1 && !(hata instanceof ApiError && hata.status < 500),
      refetchOnWindowFocus: false,
    },
  },
  queryCache: new QueryCache({ onError: (hata, sorgu) => oturumDustuyseYenile(hata, sorgu.queryKey) }),
  // Bütün komut hataları (iş kuralı ihlalleri dahil) backend'in Türkçe mesajıyla bildirim olarak gösterilir.
  mutationCache: new MutationCache({ 
    onError: (hata) => {
      hataBildir(hata)
      // Yanlış parola da 401 döner; o zaman yenilenecek bir oturum yoktur.
      if (!(hata instanceof ApiError && hata.errorCode === 'INVALID_CREDENTIALS')) oturumDustuyseYenile(hata)
    },
  }),
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <MantineProvider theme={tema}>
      <DatesProvider settings={{ locale: 'tr', firstDayOfWeek: 1 }}>
        <QueryClientProvider client={queryClient}>
          <ModalsProvider labels={{ confirm: 'Onayla', cancel: 'Vazgeç' }}>
            <Notifications position="bottom-right" />
            <BrowserRouter>
              <App />
            </BrowserRouter>
          </ModalsProvider>
        </QueryClientProvider>
      </DatesProvider>
    </MantineProvider>
  </StrictMode>,
)
