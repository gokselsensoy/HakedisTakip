import {
  IconBuildingSkyscraper,
  IconCash,
  IconChartLine,
  IconChevronLeft,
  IconChevronRight,
  IconCube,
  IconFileInvoice,
  IconFileSearch,
  IconHistory,
  IconListDetails,
  IconLogout,
  IconMap2,
  IconMenu2,
  IconUserCog,
  IconUsersGroup,
} from '@tabler/icons-react'
import { Select } from '@mantine/core'
import { useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useCikis, useFirmaDegistir, useOdemeRaporu } from '../api/hooks'
import type { Yetki } from '../api/types'
import { rolEtiketi } from '../lib/format'
import { useKullanici } from '../lib/oturum'
import { Logo } from './Logo'

const DARALT_ANAHTARI = 'hk.sidebar.daraltilmis'

const bolumler: {
  baslik: string
  ogeler: { yol: string; etiket: string; ikon: typeof IconMenu2; ekYollar: string[]; yetki?: Yetki; yalnizDemo?: boolean }[]
}[] = [
  {
    baslik: 'Hakediş',
    ogeler: [
      { yol: '/tur', etiket: 'Demo turu', ikon: IconMap2, ekYollar: [], yalnizDemo: true },
      { yol: '/sozlesmeler', etiket: 'Sözleşmeler', ikon: IconFileInvoice, ekYollar: ['/hakedisler'] },
      { yol: '/odemeler', etiket: 'Ödemeler', ikon: IconCash, ekYollar: [] },
    ],
  },
  {
    baslik: 'İhale',
    ogeler: [{ yol: '/ihaleler', etiket: 'İhaleler', ikon: IconFileSearch, ekYollar: [] }],
  },
  {
    baslik: 'Metraj',
    ogeler: [{ yol: '/modeller', etiket: 'Modeller', ikon: IconCube, ekYollar: ['/esleme'] }],
  },
  {
    baslik: 'Tanımlar',
    ogeler: [
      { yol: '/projeler', etiket: 'Projeler', ikon: IconBuildingSkyscraper, ekYollar: [] },
      { yol: '/taseronlar', etiket: 'Taşeronlar', ikon: IconUsersGroup, ekYollar: [] },
      { yol: '/birim-fiyatlar', etiket: 'Birim fiyatlar', ikon: IconListDetails, ekYollar: [] },
      { yol: '/endeksler', etiket: 'Endeksler', ikon: IconChartLine, ekYollar: [] },
    ],
  },
  {
    baslik: 'Yönetim',
    ogeler: [
      { yol: '/kullanicilar', etiket: 'Kullanıcılar', ikon: IconUserCog, ekYollar: [], yetki: 'ManageUsers' },
      { yol: '/denetim', etiket: 'İşlem kaydı', ikon: IconHistory, ekYollar: [], yetki: 'ViewAudit' },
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
  const firmaDegistir = useFirmaDegistir()
  const navigate = useNavigate()
  const geciken = useOdemeRaporu().data?.hakedisler.filter((h) => h.ozet.gecikmeGunu > 0).length ?? 0
  const gorunenBolumler = bolumler
    .map((b) => ({ ...b, ogeler: b.ogeler.filter((o) => (!o.yetki || kullanici.permissions.includes(o.yetki)) && (!o.yalnizDemo || kullanici.isDemo)) }))
    .filter((b) => b.ogeler.length)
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
          {gorunenBolumler.map((bolum) => (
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
                  {yol === '/odemeler' && geciken > 0 && (
                    <span className="hk-nav-rozet" title={`${geciken} hakedişin ödeme günü geçti`}>
                      {geciken}
                    </span>
                  )}
                </NavLink>
              ))}
            </div>
          ))}
        </nav>

        {kullanici.companies.length > 1 && !daraltilmis && (
          <Select
            m="sm"
            size="xs"
            aria-label="Firma değiştir"
            allowDeselect={false}
            data={kullanici.companies.map((f) => ({ value: f.id, label: f.name }))}
            value={kullanici.companyId}
            disabled={firmaDegistir.isPending}
            // Açık kayıt diğer firmada bulunmaz; listeye dönülür.
            onChange={(id) => id && id !== kullanici.companyId && firmaDegistir.mutate(id, { onSuccess: () => navigate('/sozlesmeler') })}
          />
        )}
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
