import { ActionIcon, Button, Checkbox, FileButton, Group, Modal, NumberInput, Stack, Table, Text, TextInput } from '@mantine/core'
import { IconCube, IconFileImport, IconPlus, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { useMetrajDosyasiOku, useMetrajKaydet } from '../api/hooks'
import { onayliMetrajGetir } from '../api/takeoff'
import type { Hakedis, HakedisKalemi, MetrajGirdisi } from '../api/types'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { formatMiktar } from '../lib/format'

type Olcu = number | string | null
interface Satir extends Omit<MetrajGirdisi, 'adet' | 'en' | 'boy' | 'yukseklik'> {
  anahtar: number
  adet: Olcu
  en: Olcu
  boy: Olcu
  yukseklik: Olcu
}

let sonAnahtar = 0
const satirYap = (g?: MetrajGirdisi): Satir => ({
  aciklama: '',
  adet: 1,
  en: null,
  boy: null,
  yukseklik: null,
  minha: false,
  kaynak: 'Elle',
  kaynakRef: null,
  ...g,
  anahtar: ++sonAnahtar,
})
const sayiya = (v: Olcu) => (v === '' || v === null ? null : Number(v))
/** Sunucudaki MetrajSatiri.Miktar ile aynı kural; burada yalnız önizleme. */
const miktar = (s: Satir) => {
  const m = Math.round((sayiya(s.adet) ?? 0) * (sayiya(s.en) ?? 1) * (sayiya(s.boy) ?? 1) * (sayiya(s.yukseklik) ?? 1) * 1000) / 1000
  return s.minha ? -m : m
}

/** Onaylı modelde bir katın henüz cetvele alınmamış elemanları */
interface ModelKati {
  kat: string
  satirlar: Satir[]
}

const olculer = ['adet', 'en', 'boy', 'yukseklik'] as const

export function MetrajModal({ hakedis: h, kalem: k, duzenlenebilir, onKapat }: {
  hakedis: Hakedis
  kalem: HakedisKalemi
  duzenlenebilir: boolean
  onKapat: () => void
}) {
  const kayitli = h.metrajSatirlari.filter((m) => m.hakedisKalemiId === k.id)
  const [satirlar, setSatirlar] = useState<Satir[]>(() => (kayitli.length ? kayitli.map(satirYap) : duzenlenebilir ? [satirYap()] : []))
  const kaydet = useMetrajKaydet(h.id)
  const oku = useMetrajDosyasiOku(h.id)

  const [modelden, setModelden] = useState<{ yukleniyor: boolean; not: string | null; katlar: ModelKati[] }>({ yukleniyor: false, not: null, katlar: [] })

  /** Onaylı IFC metrajını kat kat sunar; hangi katların bu dönem yapıldığına kullanıcı karar verir. */
  const modeldenAl = () => {
    setModelden({ yukleniyor: true, not: null, katlar: [] })
    onayliMetrajGetir(h.sozlesmeId, k.pozNo)
      .then((onayli) => {
        const cetvelde = new Set(satirlar.map((s) => s.kaynakRef))
        const odenen = new Map(h.oncekiModelMetraji.filter((o) => o.pozNo === k.pozNo).map((o) => [o.globalId, o.miktar]))
        const katlar = new Map<string, Satir[]>()
        for (const l of onayli?.lines ?? []) {
          const kalanMiktar = Math.round((l.quantity - (odenen.get(l.globalId) ?? 0)) * 1000) / 1000
          if (cetvelde.has(l.globalId) || kalanMiktar <= 0) continue
          const kat = l.storey ?? 'Katsız'
          if (!katlar.has(kat)) katlar.set(kat, [])
          katlar.get(kat)!.push(
            satirYap({ aciklama: `${kat} — ${l.element}`, adet: 1, en: null, boy: kalanMiktar, yukseklik: null, minha: false, kaynak: 'Ifc', kaynakRef: l.globalId }),
          )
        }
        setModelden({
          yukleniyor: false,
          katlar: [...katlar].map(([kat, eklenecek]) => ({ kat, satirlar: eklenecek })),
          not: !onayli
            ? 'Bu sözleşme için onaylanmış model metrajı yok.'
            : katlar.size
              ? `${onayli.revision}: bu dönem yapılan katları ekleyin. Önceki hakedişlerde ödenen elemanlar listede yoktur.`
              : 'Onaylı model metrajında bu poz için eklenecek başka eleman yok.',
        })
      })
      .catch((e) => {
        hataBildir(e)
        setModelden({ yukleniyor: false, not: null, katlar: [] })
      })
  }

  const katEkle = (eklenen: ModelKati) => {
    setSatirlar((o) => [...o.filter((s) => s.aciklama.trim()), ...eklenen.satirlar])
    setModelden((o) => ({ ...o, katlar: o.katlar.filter((x) => x.kat !== eklenen.kat) }))
  }

  const degistir = (anahtar: number, degisen: Partial<Satir>) =>
    setSatirlar((o) => o.map((s) => (s.anahtar === anahtar ? { ...s, ...degisen } : s)))
  const toplam = satirlar.reduce((t, s) => t + miktar(s), 0)
  const eksik = satirlar.some((s) => !s.aciklama.trim() || olculer.some((o) => (s[o] === null || s[o] === '' ? o === 'adet' : Number(s[o]) <= 0)))
  const kalan = k.sozlesmeMiktari - k.oncekiKumulatifMiktar
  const asiyor = toplam > kalan + 0.0005

  return (
    <Modal opened onClose={onKapat} size="xl" title={`Metraj cetveli — ${k.pozNo} ${k.tanim}`}>
      <Stack>
        <Text size="sm" c="dimmed">
          Yalnız bu dönem yapılan işi yazın. Miktar = adet × girilen ölçüler; boş bırakılan ölçü hesaba katılmaz. Minha satırı düşülür.
        </Text>
        <Table.ScrollContainer minWidth={760}>
          <Table>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Açıklama</Table.Th>
                <Table.Th w={90}>Adet</Table.Th>
                <Table.Th w={90}>En</Table.Th>
                <Table.Th w={90}>Boy</Table.Th>
                <Table.Th w={90}>Yükseklik</Table.Th>
                <Table.Th w={60}>Minha</Table.Th>
                <Table.Th ta="right">Miktar</Table.Th>
                {duzenlenebilir && <Table.Th w={40} />}
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {satirlar.map((s) => (
                <Table.Tr key={s.anahtar}>
                  <Table.Td>
                    {duzenlenebilir ? (
                      <TextInput size="xs" aria-label="Açıklama" placeholder="Zemin kat S1 kolonları" value={s.aciklama} onChange={(e) => degistir(s.anahtar, { aciklama: e.currentTarget.value })} />
                    ) : (
                      s.aciklama
                    )}
                    {s.kaynakRef && (
                      <Text size="xs" c="dimmed">
                        {s.kaynak === 'Ifc' ? 'IFC' : s.kaynak}: {s.kaynakRef}
                      </Text>
                    )}
                  </Table.Td>
                  {olculer.map((o) => (
                    <Table.Td key={o}>
                      {duzenlenebilir ? (
                        <NumberInput size="xs" aria-label={o} hideControls min={0} decimalScale={4} thousandSeparator="." decimalSeparator="," value={s[o] ?? ''} onChange={(v) => degistir(s.anahtar, { [o]: v })} />
                      ) : (
                        s[o] !== null && formatMiktar(Number(s[o]))
                      )}
                    </Table.Td>
                  ))}
                  <Table.Td>
                    <Checkbox aria-label="Minha" disabled={!duzenlenebilir} checked={s.minha} onChange={(e) => degistir(s.anahtar, { minha: e.currentTarget.checked })} />
                  </Table.Td>
                  <Table.Td ta="right" c={s.minha ? 'red' : undefined}>
                    {formatMiktar(miktar(s))}
                  </Table.Td>
                  {duzenlenebilir && (
                    <Table.Td>
                      <ActionIcon color="red" variant="subtle" aria-label="Satırı sil" onClick={() => setSatirlar((o) => o.filter((x) => x.anahtar !== s.anahtar))}>
                        <IconTrash size={16} />
                      </ActionIcon>
                    </Table.Td>
                  )}
                </Table.Tr>
              ))}
            </Table.Tbody>
            <Table.Tfoot>
              <Table.Tr>
                <Table.Th colSpan={6} ta="right">
                  Bu dönem toplamı
                </Table.Th>
                <Table.Th ta="right" c={asiyor ? 'red' : undefined}>
                  {formatMiktar(toplam)} {k.birim}
                </Table.Th>
                {duzenlenebilir && <Table.Th />}
              </Table.Tr>
            </Table.Tfoot>
          </Table>
        </Table.ScrollContainer>
        {modelden.not && (
          <Text size="sm" c="dimmed">
            {modelden.not}
          </Text>
        )}
        {modelden.katlar.length > 0 && (
          <Group gap="xs">
            {modelden.katlar.map((x) => (
              <Button key={x.kat} size="xs" variant="light" leftSection={<IconPlus size={14} />} onClick={() => katEkle(x)}>
                {x.kat}: {x.satirlar.length} eleman, {formatMiktar(x.satirlar.reduce((t, s) => t + miktar(s), 0))} {k.birim}
              </Button>
            ))}
          </Group>
        )}
        {asiyor && (
          <Text size="sm" c="red">
            Sözleşmede kalan miktar {formatMiktar(kalan)} {k.birim}. Fazlası için önce iş değişikliği onaylanmalı.
          </Text>
        )}
        {duzenlenebilir && (
          <Group justify="space-between">
            <Group gap="xs">
              <Button variant="light" leftSection={<IconPlus size={16} />} onClick={() => setSatirlar((o) => [...o, satirYap()])}>
                Satır ekle
              </Button>
              <FileButton
                accept=".xlsx,.csv"
                onChange={(file) =>
                  file &&
                  oku.mutate(file, {
                    onSuccess: (okunan) => setSatirlar((o) => [...o.filter((s) => s.aciklama.trim()), ...okunan.map(satirYap)]),
                  })
                }
              >
                {(props) => (
                  <Button {...props} variant="default" leftSection={<IconFileImport size={16} />} loading={oku.isPending}>
                    Excel’den al
                  </Button>
                )}
              </FileButton>
              <Button variant="default" leftSection={<IconCube size={16} />} loading={modelden.yukleniyor} onClick={modeldenAl}>
                Modelden al
              </Button>
            </Group>
            <Button
              variant="gold"
              loading={kaydet.isPending}
              disabled={eksik || asiyor}
              onClick={() =>
                kaydet.mutate(
                  {
                    kalemId: k.id,
                    satirlar: satirlar.map((s) => ({
                      aciklama: s.aciklama.trim(),
                      adet: Number(s.adet),
                      en: sayiya(s.en),
                      boy: sayiya(s.boy),
                      yukseklik: sayiya(s.yukseklik),
                      minha: s.minha,
                      kaynak: s.kaynak,
                      kaynakRef: s.kaynakRef,
                    })),
                  },
                  {
                    onSuccess: () => {
                      basariBildir('Metraj kaydedildi.')
                      onKapat()
                    },
                  },
                )
              }
            >
              {satirlar.length ? 'Metrajı kaydet' : 'Metrajı kaldır'}
            </Button>
          </Group>
        )}
      </Stack>
    </Modal>
  )
}
