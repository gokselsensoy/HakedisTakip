import { ActionIcon, Alert, Autocomplete, Button, Group, Modal, NumberInput, Paper, Stack, Table, Text, Textarea, TextInput, Title } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { modals } from '@mantine/modals'
import { IconCheck, IconPencil, IconPlus, IconTrash } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useLocation } from 'react-router-dom'
import { useIsDegisikligiKaydet, useIsDegisikligiOnayla, useIsDegisikligiSil, useIsDegisiklikleri } from '../api/hooks'
import type { IsDegisikligi, Sozlesme } from '../api/types'
import { basariBildir } from '../lib/bildirim'
import { formatMiktar, formatOran, formatPara, formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { BosDurum, SorguDurumu } from './Ortak'

const isaretli = (n: number) => `${n > 0 ? '+' : ''}${formatMiktar(n)}`

export function IsDegisiklikleri({ sozlesme: s }: { sozlesme: Sozlesme }) {
  const { state } = useLocation() as { state: { beklenenTaslak?: string } | null }
  const sorgu = useIsDegisiklikleri(s.id, state?.beklenenTaslak)
  const onayla = useIsDegisikligiOnayla()
  const sil = useIsDegisikligiSil()
  const duzenleyebilir = useYetki('ManageContracts')
  const onaylayabilir = useYetki('ApproveChanges')
  const [form, setForm] = useState<IsDegisikligi | 'yeni' | null>(null)

  const onayIste = (d: IsDegisikligi) =>
    modals.openConfirmModal({
      title: `${d.no} no’lu iş değişikliği onaylansın mı?`,
      children: (
        <Stack gap="xs">
          <Text size="sm">
            Sözleşme miktarları <b>{formatPara(d.netTutar)}</b> değişir ve onaydan sonra geri alınamaz.
          </Text>
          {d.limitAsiliyor && (
            <Alert color="red">Bu değişiklikle iş artışı sözleşmedeki sınırı aşıyor. Sınır üstü artış için idarenin ayrıca izni gerekir.</Alert>
          )}
        </Stack>
      ),
      labels: { confirm: 'Onayla', cancel: 'Vazgeç' },
      onConfirm: () => onayla.mutate(d.id, { onSuccess: () => basariBildir('İş değişikliği onaylandı.') }),
    })

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <div>
          <Title order={4} className="hk-section-title">
            İş artışı ve eksilişi
          </Title>
          <Text size="sm" c="dimmed">
            İlk bedel {formatPara(s.ilkSozlesmeBedeli)}, güncel bedel {formatPara(s.sozlesmeBedeli)}
            {s.isArtisiOrani !== 0 && ` (${s.isArtisiOrani > 0 ? '+' : '−'}${formatOran(Math.abs(s.isArtisiOrani))})`}
            {s.profil.isArtisiLimitOrani > 0 && `. Sınır: ${formatOran(s.profil.isArtisiLimitOrani)}`}
          </Text>
        </div>
        {duzenleyebilir && (
          <Button variant="light" leftSection={<IconPlus size={16} />} onClick={() => setForm('yeni')}>
            Yeni değişiklik
          </Button>
        )}
      </Group>
      <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
        {sorgu.data?.length ? (
          <Stack>
            {sorgu.data.map((d) => (
              <div key={d.id}>
                <Group justify="space-between">
                  <Group gap="xs">
                    <Text fw={600}>
                      {d.no}. {d.gerekce}
                    </Text>
                    <span className={`hk-tag ${d.durum === 'Onaylandi' ? 'onayli' : 'taslak'}`}>{d.durum === 'Onaylandi' ? 'Onaylandı' : 'Taslak'}</span>
                    {d.kaynakRef && <span className="hk-tag bekliyor">IFC revizyonundan</span>}
                    <Text size="sm" c="dimmed">
                      {formatTarih(d.tarih)}
                    </Text>
                  </Group>
                  {d.durum === 'Taslak' && (
                    <Group gap={4}>
                      {duzenleyebilir && (
                        <>
                          <ActionIcon variant="subtle" aria-label="Düzenle" onClick={() => setForm(d)}>
                            <IconPencil size={16} />
                          </ActionIcon>
                          <ActionIcon
                            color="red"
                            variant="subtle"
                            aria-label="Taslağı sil"
                            loading={sil.isPending && sil.variables === d.id}
                            onClick={() =>
                              modals.openConfirmModal({
                                title: `${d.no} no’lu taslak silinsin mi?`,
                                labels: { confirm: 'Sil', cancel: 'Vazgeç' },
                                confirmProps: { color: 'red' },
                                onConfirm: () => sil.mutate(d.id),
                              })
                            }
                          >
                            <IconTrash size={16} />
                          </ActionIcon>
                        </>
                      )}
                      {onaylayabilir && (
                        <Button size="xs" leftSection={<IconCheck size={14} />} loading={onayla.isPending && onayla.variables === d.id} onClick={() => onayIste(d)}>
                          Onayla
                        </Button>
                      )}
                    </Group>
                  )}
                </Group>
                <Table.ScrollContainer minWidth={600}>
                  <Table>
                    <Table.Tbody>
                      {d.satirlar.map((x) => (
                        <Table.Tr key={x.pozNo}>
                          <Table.Td fw={600}>{x.pozNo}</Table.Td>
                          <Table.Td>
                            {x.tanim}
                            {x.yeniPoz && (
                              <Text span size="xs" c="dimmed">
                                {' '}
                                (yeni poz)
                              </Text>
                            )}
                          </Table.Td>
                          <Table.Td ta="right" c={x.miktarFarki < 0 ? 'red' : undefined}>
                            {isaretli(x.miktarFarki)} {x.birim}
                          </Table.Td>
                          <Table.Td ta="right">{x.birimFiyat ? formatPara(x.birimFiyat) : 'Fiyat girilmedi'}</Table.Td>
                          <Table.Td ta="right">{formatPara(x.tutar)}</Table.Td>
                        </Table.Tr>
                      ))}
                    </Table.Tbody>
                    <Table.Tfoot>
                      <Table.Tr>
                        <Table.Th colSpan={4} ta="right">
                          Net tutar{d.ekTeminatTutari > 0 && ` (istenecek ek kesin teminat: ${formatPara(d.ekTeminatTutari)})`}
                        </Table.Th>
                        <Table.Th ta="right">{formatPara(d.netTutar)}</Table.Th>
                      </Table.Tr>
                    </Table.Tfoot>
                  </Table>
                </Table.ScrollContainer>
              </div>
            ))}
          </Stack>
        ) : (
          <BosDurum>İş değişikliği yok.</BosDurum>
        )}
      </SorguDurumu>
      {form && <DegisiklikFormu sozlesme={s} degisiklik={form === 'yeni' ? null : form} onKapat={() => setForm(null)} />}
    </Paper>
  )
}

interface Satir {
  anahtar: number
  pozNo: string
  tanim: string
  birim: string
  miktarFarki: number | string
  birimFiyat: number | string
}
let sonAnahtar = 0
const bosSatir = (): Satir => ({ anahtar: ++sonAnahtar, pozNo: '', tanim: '', birim: '', miktarFarki: '', birimFiyat: '' })

function DegisiklikFormu({ sozlesme: s, degisiklik: d, onKapat }: { sozlesme: Sozlesme; degisiklik: IsDegisikligi | null; onKapat: () => void }) {
  const kaydet = useIsDegisikligiKaydet(s.id)
  const [tarih, setTarih] = useState<string | null>(d?.tarih ?? dayjs().format('YYYY-MM-DD'))
  const [gerekce, setGerekce] = useState(d?.gerekce ?? '')
  const [satirlar, setSatirlar] = useState<Satir[]>(() => (d ? d.satirlar.map((x) => ({ ...x, anahtar: ++sonAnahtar })) : [bosSatir()]))
  const degistir = (anahtar: number, y: Partial<Satir>) => setSatirlar((o) => o.map((x) => (x.anahtar === anahtar ? { ...x, ...y } : x)))
  const kalem = (poz: string) => s.kalemler.find((k) => k.pozNo === poz.trim())
  const eksik =
    !tarih || !gerekce.trim() || !satirlar.length || satirlar.some((x) => !x.pozNo.trim() || !Number(x.miktarFarki) || (!kalem(x.pozNo) && (!x.tanim.trim() || !x.birim.trim())))

  return (
    <Modal opened onClose={onKapat} size="xl" title={d ? `${d.no} no’lu iş değişikliği` : 'Yeni iş değişikliği'}>
      <Stack>
        <Group align="flex-start">
          <DateInput label="Tarih" valueFormat="DD.MM.YYYY" w={150} value={tarih} onChange={setTarih} disabled={!!d} />
          <Textarea label="Gerekçe" style={{ flex: 1 }} autosize value={gerekce} onChange={(e) => setGerekce(e.currentTarget.value)} disabled={!!d} />
        </Group>
        <Text size="sm" c="dimmed">
          Artış için pozitif, eksiliş için negatif miktar girin. Sözleşmede olmayan poz yeni kalem olarak eklenir; fiyatı onaydan önce girilmelidir.
        </Text>
        {satirlar.map((x) => {
          const k = kalem(x.pozNo)
          return (
            <Group key={x.anahtar} gap="xs" align="flex-start">
              <Autocomplete
                w={150}
                size="xs"
                placeholder="Poz no"
                aria-label="Poz no"
                data={s.kalemler.map((y) => y.pozNo)}
                value={x.pozNo}
                onChange={(v) => degistir(x.anahtar, { pozNo: v })}
              />
              <TextInput size="xs" style={{ flex: 1, minWidth: 140 }} placeholder="Tanım" aria-label="Tanım" disabled={!!k} value={k?.tanim ?? x.tanim} onChange={(e) => degistir(x.anahtar, { tanim: e.currentTarget.value })} />
              <TextInput size="xs" w={70} placeholder="Birim" aria-label="Birim" disabled={!!k} value={k?.birim ?? x.birim} onChange={(e) => degistir(x.anahtar, { birim: e.currentTarget.value })} />
              <NumberInput size="xs" w={110} placeholder="Miktar farkı" aria-label="Miktar farkı" hideControls decimalScale={3} thousandSeparator="." decimalSeparator="," value={x.miktarFarki} onChange={(v) => degistir(x.anahtar, { miktarFarki: v })} />
              <NumberInput size="xs" w={120} placeholder="Birim fiyat" aria-label="Birim fiyat" hideControls min={0} decimalScale={2} thousandSeparator="." decimalSeparator="," disabled={!!k} value={k?.birimFiyat ?? x.birimFiyat} onChange={(v) => degistir(x.anahtar, { birimFiyat: v })} />
              <ActionIcon color="red" variant="subtle" aria-label="Satırı sil" onClick={() => setSatirlar((o) => o.filter((y) => y.anahtar !== x.anahtar))}>
                <IconTrash size={16} />
              </ActionIcon>
            </Group>
          )
        })}
        <Group justify="space-between">
          <Button variant="light" leftSection={<IconPlus size={16} />} onClick={() => setSatirlar((o) => [...o, bosSatir()])}>
            Satır ekle
          </Button>
          <Button
            variant="gold"
            disabled={eksik}
            loading={kaydet.isPending}
            onClick={() =>
              kaydet.mutate(
                {
                  id: d?.id,
                  tarih: tarih!,
                  gerekce: gerekce.trim(),
                  satirlar: satirlar.map((x) => ({
                    pozNo: x.pozNo.trim(),
                    tanim: x.tanim.trim() || null,
                    birim: x.birim.trim() || null,
                    miktarFarki: Number(x.miktarFarki),
                    birimFiyat: Number(x.birimFiyat) || null,
                  })),
                },
                {
                  onSuccess: () => {
                    basariBildir('Taslak kaydedildi.')
                    onKapat()
                  },
                },
              )
            }
          >
            Taslağı kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
