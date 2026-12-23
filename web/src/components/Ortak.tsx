import { Alert, Skeleton, Stack, Text } from '@mantine/core'
import { IconAlertCircle, IconInbox } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import type { HakedisDurumu, OdemeDurumu, OdemeOzeti, SozlesmeDurumu } from '../api/types'
import { hakedisDurumEtiketi, odemeDurumuEtiketi, sozlesmeDurumEtiketi } from '../lib/format'

const selamlama = () => {
  const saat = new Date().getHours()
  return saat < 12 ? 'Günaydın' : saat < 18 ? 'İyi günler' : 'İyi akşamlar'
}

export function SayfaBasligi({
  baslik,
  aciklama,
  sag,
  ust,
}: {
  baslik: ReactNode
  aciklama?: ReactNode
  sag?: ReactNode
  /** Başlığın üstündeki küçük satır; verilmezse selamlama gösterilir. */
  ust?: ReactNode
}) {
  return (
    <header className="hk-page-head">
      <div>
        <div className="hk-greeting">{ust ?? selamlama()}</div>
        <h1>{baslik}</h1>
        {aciklama && <div className="hk-page-desc">{aciklama}</div>}
      </div>
      {sag && <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>{sag}</div>}
    </header>
  )
}

/** Sorgu yüklenirken / hata verdiğinde ortak görünüm. */
export function SorguDurumu({ yukleniyor, hata, children }: { yukleniyor: boolean; hata: unknown; children: ReactNode }) {
  if (yukleniyor)
    return (
      <Stack gap="sm">
        <Skeleton h={90} radius="lg" />
        <Skeleton h={260} radius="lg" />
      </Stack>
    )
  if (hata)
    return (
      <Alert color="red" icon={<IconAlertCircle />} title="Veri yüklenemedi" radius="md">
        {hata instanceof Error ? hata.message : String(hata)}
      </Alert>
    )
  return <>{children}</>
}

export function BosDurum({ children }: { children: ReactNode }) {
  return (
    <Stack align="center" gap={10} py={40}>
      <span
        style={{
          display: 'grid',
          placeItems: 'center',
          width: 56,
          height: 56,
          borderRadius: '50%',
          background: 'var(--hk-olive-800)',
          color: 'var(--hk-gold-200)',
        }}
      >
        <IconInbox size={26} stroke={1.6} />
      </span>
      <Text c="dimmed" ta="center">
        {children}
      </Text>
    </Stack>
  )
}

const hakedisEtiketSinifi: Record<HakedisDurumu, string> = {
  Taslak: 'taslak',
  Onayda: 'bekliyor',
  Onaylandi: 'onayli',
}

export const HakedisDurumRozeti = ({ durum }: { durum: HakedisDurumu }) => (
  <span className={`hk-tag ${hakedisEtiketSinifi[durum]}`}>{hakedisDurumEtiketi[durum]}</span>
)

export const SozlesmeDurumRozeti = ({ durum }: { durum: SozlesmeDurumu }) => (
  <span className={`hk-tag ${durum === 'Aktif' ? 'onayli' : 'taslak'}`}>{sozlesmeDurumEtiketi[durum]}</span>
)

const odemeEtiketSinifi: Record<OdemeDurumu, string> = { Bekliyor: 'bekliyor', KismiOdendi: 'bekliyor', Odendi: 'onayli', OdemeYok: 'taslak' }

export const OdemeDurumRozeti = ({ ozet }: { ozet: OdemeOzeti }) => (
  <span className={`hk-tag ${odemeEtiketSinifi[ozet.durum]}`}>
    {odemeDurumuEtiketi[ozet.durum]}
    {ozet.gecikmeGunu > 0 && ` · ${ozet.gecikmeGunu} gün gecikti`}
  </span>
)

/** Küçük özet kartı: altın üst etiket, büyük rakam, gri alt satır. */
export function OzetKarti({
  etiket,
  deger,
  alt,
  tur,
}: {
  etiket: ReactNode
  deger: ReactNode
  alt?: ReactNode
  tur?: 'kesinti' | 'hero'
}) {
  return (
    <div className={tur === 'hero' ? 'hk-hero' : `hk-stat${tur === 'kesinti' ? ' kesinti' : ''}`}>
      <span className="hk-stat-label">{etiket}</span>
      <span className="hk-stat-value">{deger}</span>
      {alt && <span className="hk-stat-sub">{alt}</span>}
    </div>
  )
}
