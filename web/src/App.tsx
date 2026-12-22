import { Alert, Button, Center, Loader, Stack } from '@mantine/core'
import { Navigate, Route, Routes } from 'react-router-dom'
import { ApiError } from './api/client'
import { useOturum } from './api/hooks'
import { Layout } from './components/Layout'
import { OturumContext } from './lib/oturum'
import { BirimFiyatlarPage } from './pages/BirimFiyatlarPage'
import { GirisPage } from './pages/GirisPage'
import { HakedisDetayPage } from './pages/HakedisDetayPage'
import { ProjelerPage } from './pages/ProjelerPage'
import { SozlesmeDetayPage } from './pages/SozlesmeDetayPage'
import { SozlesmelerPage } from './pages/SozlesmelerPage'
import { TaseronlarPage } from './pages/TaseronlarPage'

export default function App() {
  const oturum = useOturum()

  if (oturum.isPending)
    return (
      <Center h="100vh">
        <Loader />
      </Center>
    )
  if (oturum.error instanceof ApiError && oturum.error.status === 401) return <GirisPage />
  if (!oturum.data)
    return (
      <Center h="100vh" p="md">
        <Stack>
          <Alert color="red" title="Sunucuya ulaşılamadı">
            {oturum.error?.message}
          </Alert>
          <Button variant="default" onClick={() => oturum.refetch()}>
            Tekrar dene
          </Button>
        </Stack>
      </Center>
    )

  return (
    <OturumContext value={oturum.data}>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<Navigate to="/sozlesmeler" replace />} />
          <Route path="projeler" element={<ProjelerPage />} />
          <Route path="taseronlar" element={<TaseronlarPage />} />
          <Route path="birim-fiyatlar" element={<BirimFiyatlarPage />} />
          <Route path="sozlesmeler" element={<SozlesmelerPage />} />
          <Route path="sozlesmeler/:id" element={<SozlesmeDetayPage />} />
          <Route path="hakedisler/:id" element={<HakedisDetayPage />} />
          <Route path="*" element={<Navigate to="/sozlesmeler" replace />} />
        </Route>
      </Routes>
    </OturumContext>
  )
}
