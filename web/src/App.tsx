import { Alert, Button, Center, Loader, Stack } from '@mantine/core'
import { Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { ApiError } from './api/client'
import { useOturum } from './api/hooks'
import { Layout } from './components/Layout'
import { OturumContext } from './lib/oturum'
import { BirimFiyatlarPage } from './pages/BirimFiyatlarPage'
import { DavetPage } from './pages/DavetPage'
import { DenetimPage } from './pages/DenetimPage'
import { EndekslerPage } from './pages/EndekslerPage'
import { EslemePage } from './pages/EslemePage'
import { GirisPage } from './pages/GirisPage'
import { HakedisDetayPage } from './pages/HakedisDetayPage'
import { IhaleDetayPage } from './pages/IhaleDetayPage'
import { IhalelerPage } from './pages/IhalelerPage'
import { KullanicilarPage } from './pages/KullanicilarPage'
import { ModellerPage } from './pages/ModellerPage'
import { ModelMetrajPage } from './pages/ModelMetrajPage'
import { OdemelerPage } from './pages/OdemelerPage'
import { ProjelerPage } from './pages/ProjelerPage'
import { RevizyonFarkiPage } from './pages/RevizyonFarkiPage'
import { SozlesmeDetayPage } from './pages/SozlesmeDetayPage'
import { SozlesmelerPage } from './pages/SozlesmelerPage'
import { TaseronlarPage } from './pages/TaseronlarPage'
import { TurPage } from './pages/TurPage'

export default function App() {
  const oturum = useOturum()
  const { pathname } = useLocation()

  // Davet, oturum açık olsun olmasın aynı sayfadan kabul edilir.
  if (pathname === '/davet') return <DavetPage />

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
          <Route index element={<Navigate to={oturum.data.isDemo ? '/tur' : '/sozlesmeler'} replace />} />
          {oturum.data.isDemo && <Route path="tur" element={<TurPage />} />}
          <Route path="projeler" element={<ProjelerPage />} />
          <Route path="taseronlar" element={<TaseronlarPage />} />
          <Route path="birim-fiyatlar" element={<BirimFiyatlarPage />} />
          <Route path="ihaleler" element={<IhalelerPage />} />
          <Route path="ihaleler/:id" element={<IhaleDetayPage />} />
          <Route path="modeller" element={<ModellerPage />} />
          <Route path="modeller/:id" element={<ModelMetrajPage />} />
          <Route path="modeller/:id/fark" element={<RevizyonFarkiPage />} />
          <Route path="esleme" element={<EslemePage />} />
          <Route path="endeksler" element={<EndekslerPage />} />
          {oturum.data.permissions.includes('ManageUsers') && <Route path="kullanicilar" element={<KullanicilarPage />} />}
          {oturum.data.permissions.includes('ViewAudit') && <Route path="denetim" element={<DenetimPage />} />}
          <Route path="odemeler" element={<OdemelerPage />} />
          <Route path="sozlesmeler" element={<SozlesmelerPage />} />
          <Route path="sozlesmeler/:id" element={<SozlesmeDetayPage />} />
          <Route path="hakedisler/:id" element={<HakedisDetayPage />} />
          <Route path="*" element={<Navigate to="/sozlesmeler" replace />} />
        </Route>
      </Routes>
    </OturumContext>
  )
}
