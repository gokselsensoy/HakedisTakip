import { Navigate, Route, Routes } from 'react-router-dom'
import { Layout } from './components/Layout'
import { HakedisDetayPage } from './pages/HakedisDetayPage'
import { ProjelerPage } from './pages/ProjelerPage'
import { SozlesmeDetayPage } from './pages/SozlesmeDetayPage'
import { SozlesmelerPage } from './pages/SozlesmelerPage'
import { TaseronlarPage } from './pages/TaseronlarPage'

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Navigate to="/sozlesmeler" replace />} />
        <Route path="projeler" element={<ProjelerPage />} />
        <Route path="taseronlar" element={<TaseronlarPage />} />
        <Route path="sozlesmeler" element={<SozlesmelerPage />} />
        <Route path="sozlesmeler/:id" element={<SozlesmeDetayPage />} />
        <Route path="hakedisler/:id" element={<HakedisDetayPage />} />
        <Route path="*" element={<Navigate to="/sozlesmeler" replace />} />
      </Route>
    </Routes>
  )
}
