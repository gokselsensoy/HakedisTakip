import { Alert, Badge, Center, Group, Loader, Stack, Text, Title } from '@mantine/core'
import { IconAlertCircle } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import type { HakedisDurumu, SozlesmeDurumu } from '../api/types'
import { hakedisDurumEtiketi, hakedisDurumRengi, sozlesmeDurumEtiketi } from '../lib/format'

export function SayfaBasligi({ baslik, aciklama, sag }: { baslik: ReactNode; aciklama?: ReactNode; sag?: ReactNode }) {
  return (
    <Group justify="space-between" align="flex-end" mb="lg" wrap="wrap">
      <Stack gap={2}>
        <Title order={2}>{baslik}</Title>
        {aciklama && <Text c="dimmed">{aciklama}</Text>}
      </Stack>
      {sag && <Group gap="sm">{sag}</Group>}
    </Group>
  )
}

/** Sorgu yüklenirken / hata verdiğinde ortak görünüm. */
export function SorguDurumu({ yukleniyor, hata, children }: { yukleniyor: boolean; hata: unknown; children: ReactNode }) {
  if (yukleniyor)
    return (
      <Center py="xl">
        <Loader />
      </Center>
    )
  if (hata)
    return (
      <Alert color="red" icon={<IconAlertCircle />} title="Veri yüklenemedi">
        {hata instanceof Error ? hata.message : String(hata)}
      </Alert>
    )
  return <>{children}</>
}

export function BosDurum({ children }: { children: ReactNode }) {
  return (
    <Text c="dimmed" ta="center" py="xl">
      {children}
    </Text>
  )
}

export const HakedisDurumRozeti = ({ durum }: { durum: HakedisDurumu }) => (
  <Badge color={hakedisDurumRengi[durum]} variant="light" miw="max-content">
    {hakedisDurumEtiketi[durum]}
  </Badge>
)

export const SozlesmeDurumRozeti = ({ durum }: { durum: SozlesmeDurumu }) => (
  <Badge color={durum === 'Aktif' ? 'teal' : 'gray'} variant="light" miw="max-content">
    {sozlesmeDurumEtiketi[durum]}
  </Badge>
)
