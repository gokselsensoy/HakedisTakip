import { ActionIcon, Autocomplete, Button, Checkbox, Group, Modal, NumberInput, Select, Stack, Text } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { IconPlus, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { useBirimFiyatlar } from '../api/hooks'
import { useTipEsle } from '../api/takeoff'
import type { MetrajKalemi, OlcuTemeli } from '../api/types'
import { basariBildir } from '../lib/bildirim'
import { olcuTemelleri, sinifAdi } from '../lib/takeoff'

/** Katalogda arayarak poz no girişi. */
export function PozGirisi({ deger, onDegis, tarih, etiket = 'Poz no' }: { deger: string; onDegis: (v: string) => void; tarih: string | null; etiket?: string }) {
  const [arama] = useDebouncedValue(deger, 250)
  const fiyatlar = useBirimFiyatlar(tarih, arama, 1, 10, arama.trim().length > 1)
  const pozlar = new Map(fiyatlar.data?.items.map((p) => [p.pozCode, p]))
  return (
    <Autocomplete
      label={etiket}
      placeholder="15.150.1006 veya beton"
      w={210}
      comboboxProps={{ width: 420, position: 'bottom-start' }}
      data={[...pozlar.keys()]}
      filter={({ options }) => options}
      renderOption={({ option }) => (
        <Text size="sm">
          <b>{option.value}</b> {pozlar.get(option.value)?.description} ({pozlar.get(option.value)?.unit})
        </Text>
      )}
      value={deger}
      onChange={onDegis}
    />
  )
}

interface Satir {
  anahtar: number
  pozCode: string
  basis: OlcuTemeli
  factor: number | string
}
let sonAnahtar = 0

const VARSAYILAN_OLCU: Record<string, OlcuTemeli> = { IfcWindow: 'Count', IfcDoor: 'Count', IfcWall: 'SideArea', IfcCovering: 'SideArea' }

/** Bir eleman tipine poz bağlar; aynı tipteki bütün elemanlara ve sonraki revizyonlara uygulanır. */
export function TipEslemeModal({ ifcClass, typeName, mevcut, haric, tarih, onKapat }: {
  ifcClass: string
  typeName: string
  /** Tipin şu an metraja girdiği pozlar (tip eşlemesi veya genel kuraldan). */
  mevcut: MetrajKalemi[]
  haric: boolean
  tarih: string | null
  onKapat: () => void
}) {
  const kaydet = useTipEsle()
  const satirYap = (pozCode = '', basis: OlcuTemeli = VARSAYILAN_OLCU[ifcClass] ?? 'Volume'): Satir => ({ anahtar: ++sonAnahtar, pozCode, basis, factor: 1 })
  const [satirlar, setSatirlar] = useState<Satir[]>(() => (mevcut.length ? mevcut.map((l) => satirYap(l.pozCode, l.basis)) : [satirYap()]))
  const [disarida, setDisarida] = useState(haric)
  const degistir = (anahtar: number, degisen: Partial<Satir>) => setSatirlar((o) => o.map((s) => (s.anahtar === anahtar ? { ...s, ...degisen } : s)))

  const gonder = (items: Satir[], excluded: boolean) =>
    kaydet.mutate(
      { ifcClass, typeName, excluded, items: items.map(({ pozCode, basis, factor }) => ({ pozCode: pozCode.trim(), basis, factor: Number(factor) })) },
      {
        onSuccess: () => {
          basariBildir('Eşleme kaydedildi; metraj yeniden hesaplandı.')
          onKapat()
        },
      },
    )

  return (
    <Modal opened onClose={onKapat} size="lg" title={`${sinifAdi(ifcClass)} — ${typeName || 'tipsiz'}`}>
      <Stack>
        <Text size="sm" c="dimmed">
          Bu tipteki bütün elemanlar aşağıdaki pozlara girer. Eşleme sonraki revizyonlarda da geçerlidir ve genel kuralların önüne geçer.
        </Text>
        <Checkbox label="Bu tip metraja girmez" checked={disarida} onChange={(e) => setDisarida(e.currentTarget.checked)} />
        {!disarida && (
          <>
            {satirlar.map((s) => (
              <Group key={s.anahtar} align="flex-end" gap="xs">
                <PozGirisi deger={s.pozCode} onDegis={(v) => degistir(s.anahtar, { pozCode: v })} tarih={tarih} />
                <Select label="Ölçü" w={190} allowDeselect={false} data={olcuTemelleri} value={s.basis} onChange={(v) => v && degistir(s.anahtar, { basis: v as OlcuTemeli })} />
                <NumberInput label="Çarpan" w={90} hideControls min={0} decimalScale={4} decimalSeparator="," value={s.factor} onChange={(v) => degistir(s.anahtar, { factor: v })} />
                <ActionIcon color="red" variant="subtle" size="lg" aria-label="Pozu çıkar" onClick={() => setSatirlar((o) => o.filter((x) => x.anahtar !== s.anahtar))}>
                  <IconTrash size={16} />
                </ActionIcon>
              </Group>
            ))}
            <Group>
              <Button size="xs" variant="light" leftSection={<IconPlus size={14} />} onClick={() => setSatirlar((o) => [...o, satirYap()])}>
                Poz ekle
              </Button>
            </Group>
          </>
        )}
        <Group justify="space-between">
          <Button variant="default" loading={kaydet.isPending} onClick={() => gonder([], false)}>
            Genel kurallara dön
          </Button>
          <Button
            variant="gold"
            loading={kaydet.isPending}
            disabled={!disarida && (!satirlar.length || satirlar.some((s) => !s.pozCode.trim() || !(Number(s.factor) > 0)))}
            onClick={() => gonder(disarida ? [] : satirlar, disarida)}
          >
            Kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
