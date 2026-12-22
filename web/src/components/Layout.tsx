import {
  IconBuildingSkyscraper,
  IconChevronLeft,
  IconChevronRight,
  IconFileInvoice,
  IconListDetails,
  IconLogout,
  IconMenu2,
  IconUsersGroup,
} from '@tabler/icons-react'
import { useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom'
import { useCikis } from '../api/hooks'
import { rolEtiketi } from '../lib/format'
import { useKullanici } from '../lib/oturum'
import { Logo } from './Logo'

const DARALT_ANAHTARI = 'hk.sidebar.daraltilmis'

const bolumler = [
  {
    baslik: 'Hakediş',
    ogeler: [{ yol: '/sozlesmeler', etiket: 'Sözleşmeler', ikon: IconFileInvoice, ekYollar: ['/hakedisler'] }],
  },
  {
    baslik: 'Tanımlar',
    ogeler: [
      { yol: '/projeler', etiket: 'Projeler', ikon: IconBuildingSkyscraper, ekYollar: [] },
      { yol: '/taseronlar', etiket: 'Taşeronlar', ikon: IconUsersGroup, ekYollar: [] },
      { yol: '/birim-fiyatlar', etiket: 'Birim fiyatlar', ikon: IconListDetails, ekYollar: [] },
    ],
  },
]

/** Ana iskelet: solda koyu zeytin yeşili menü (masaüstünde daraltılabilir, mobilde çekmece), sağda sayfa. */
export function Layout() {
  const [daraltilmis, setDaraltilmis] = useState(() => localStorage.getItem(DARALT_ANAHTARI) === '1')
  const [mobilAcik, setMobilAcik] = useState(false)
  const { pathname } = useLocation()
  const kullanici = useKullanici()
  const cikis = useCikis()
  const basHarfler = kullanici.fullName.split(/\s+/).map((p) => p[0]).slice(0, 2).join('').toLocaleUpperCase('tr')

  const daraltDegistir = () => {
    const yeni = !daraltilmis
    setDaraltilmis(yeni)
    localStorage.setItem(DARALT_ANAHTARI, yeni ? '1' : '0')
  }

  return (
    <div className={`hk-shell${daraltilmis ? ' daraltilmis' : ''}${mobilAcik ? ' mobil-acik' : ''}`}>
      <aside className="hk-sidebar" aria-label="Ana menü">
        <div className="hk-sidebar-head">
          <Link to="/" className="hk-brand" aria-label="Ana sayfa" onClick={() => setMobilAcik(false)}>
            <Logo koyuZemin />
          </Link>
        </div>

        <nav className="hk-nav">
          {bolumler.map((bolum) => (
            <div className="hk-nav-section" key={bolum.baslik}>
              <span className="hk-nav-title">{bolum.baslik}</span>
              {bolum.ogeler.map(({ yol, etiket, ikon: Ikon, ekYollar }) => (
                <NavLink
                  key={yol}
                  to={yol}
                  title={daraltilmis ? etiket : undefined}
                  onClick={() => setMobilAcik(false)}
                  // Hakediş detayı da Sözleşmeler menüsüne aittir.
                  className={({ isActive }) =>
                    `hk-nav-link${isActive || ekYollar.some((y) => pathname.startsWith(y)) ? ' aktif' : ''}`
                  }
                >
                  <Ikon size={20} stroke={1.7} />
                  <span className="hk-nav-label">{etiket}</span>
                </NavLink>
              ))}
            </div>
          ))}
        </nav>

        <div className="hk-sidebar-foot">
          <div className="hk-user">
            <span className="hk-avatar">{basHarfler}</span>
            <span className="hk-user-info">
              <strong title={kullanici.fullName}>{kullanici.fullName}</strong>
              <small title={kullanici.companyName}>
                {rolEtiketi[kullanici.role]} · {kullanici.companyName}
              </small>
            </span>
          </div>
          <div className="hk-foot-actions">
            <button type="button" className="hk-collapse" onClick={() => cikis.mutate()} disabled={cikis.isPending} aria-label="Çıkış yap" title="Çıkış yap">
              <IconLogout size={17} />
            </button>
            <button
              type="button"
              className="hk-collapse hk-daralt"
              onClick={daraltDegistir}
              aria-label={daraltilmis ? 'Menüyü genişlet' : 'Menüyü daralt'}
            >
              {daraltilmis ? <IconChevronRight size={18} /> : <IconChevronLeft size={18} />}
            </button>
          </div>
        </div>
      </aside>

      <div className="hk-backdrop" onClick={() => setMobilAcik(false)} />

      <div className="hk-content">
        <main className="hk-page">
          <button type="button" className="hk-menu-button" onClick={() => setMobilAcik(true)} aria-label="Menüyü aç">
            <IconMenu2 size={20} />
          </button>
          <Outlet />
        </main>
      </div>
    </div>
  )
}
