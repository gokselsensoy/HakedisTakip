import { ActionIcon, Button, Checkbox, Group, Modal, NumberInput, Paper, SimpleGrid, Stack, Table, Text, TextInput, Title } from '@mantine/core'
import { MonthPickerInput } from '@mantine/dates'
import { IconPencil, IconTrash } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useFiyatFarkiKaydet, useIsProgramiKaydet, useOnayAsamalariKaydet } from '../api/hooks'
import type { OnayAsamasi, Sozlesme } from '../api/types'
import { basariBildir } from '../lib/bildirim'
import { asamaEtiketi, formatAy, formatPara, girdiGruplari } from '../lib/format'
import { useYetki } from '../lib/oturum'

const asamalar = Object.keys(asamaEtiketi) as OnayAsamasi[]

/** Onay aşamaları, fiyat farkı katsayıları ve iş programı. Taslak sözleşmede değiştirilir. */
export function SozlesmeAyarlari({ sozlesme: s }: { sozlesme: Sozlesme }) {
  const yetkili = useYetki('ManageContracts')
  const taslak = yetkili && s.durum === 'Taslak'
  const [acik, setAcik] = useState<'onay' | 'fiyat' | 'program' | null>(null)
  const kapat = () => setAcik(null)
  const programToplami = s.isProgrami.reduce((t, a) => t + a.tutar, 0)

  return (
    <SimpleGrid cols={{ base: 1, lg: 3 }}>
      <Kutu baslik="Onay aşamaları" onDuzenle={taslak ? () => setAcik('onay') : undefined}>
        <Text size="sm">{s.onayAsamalari.map((a) => asamaEtiketi[a]).join(' → ')}</Text>
      </Kutu>
      <Kutu baslik="Fiyat farkı" onDuzenle={taslak ? () => setAcik('fiyat') : undefined}>
        {s.fiyatFarki ? (
          <>
            <Text size="sm">
              Temel endeks ayı {formatAy(s.fiyatFarki.temelAy)}, B = {s.fiyatFarki.bKatsayisi.toLocaleString('tr-TR')}
            </Text>
            <Text size="xs" c="dimmed">
              {s.fiyatFarki.bilesenler
                .map((b) => `${girdiGruplari.find((g) => g.grup === b.grup)?.sembol} = ${b.agirlik.toLocaleString('tr-TR')} (${b.endeksKodu})`)
                .join(' · ')}
            </Text>
          </>
        ) : (
          <Text size="sm" c="dimmed">
            Bu sözleşmede fiyat farkı hesaplanmıyor.
          </Text>
        )}
      </Kutu>
      <Kutu baslik="İş programı" onDuzenle={taslak ? () => setAcik('program') : undefined}>
        {s.isProgrami.length ? (
          <Text size="sm">
            {s.isProgrami.length} ay, {formatAy(s.isProgrami[0].ay)} – {formatAy(s.isProgrami[s.isProgrami.length - 1].ay)}, toplam {formatPara(programToplami)}
          </Text>
        ) : (
          <Text size="sm" c="dimmed">
            Girilmedi. Fiyat farkında iş, yapıldığı ayın endeksiyle hesaplanır.
          </Text>
        )}
      </Kutu>

      {acik === 'onay' && <OnayModali sozlesme={s} onKapat={kapat} />}
      {acik === 'fiyat' && <FiyatFarkiModali sozlesme={s} onKapat={kapat} />}
      {acik === 'program' && <IsProgramiModali sozlesme={s} onKapat={kapat} />}
    </SimpleGrid>
  )
}

function Kutu({ baslik, onDuzenle, children }: { baslik: string; onDuzenle?: () => void; children: React.ReactNode }) {
  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="xs">
        <Title order={4} className="hk-section-title">
          {baslik}
        </Title>
        {onDuzenle && (
          <ActionIcon variant="subtle" aria-label={`${baslik}: düzenle`} onClick={onDuzenle}>
            <IconPencil size={16} />
          </ActionIcon>
        )}
      </Group>
      {children}
    </Paper>
  )
}

function OnayModali({ sozlesme: s, onKapat }: { sozlesme: Sozlesme; onKapat: () => void }) {
  const kaydet = useOnayAsamalariKaydet(s.id)
  const [secili, setSecili] = useState<string[]>(s.onayAsamalari)
  return (
    <Modal opened onClose={onKapat} title="Onay aşamaları">
      <Stack>
        <Checkbox.Group value={secili} onChange={setSecili} description="Hakediş seçilen aşamalardan yazılı sırayla geçer.">
          <Stack gap="xs" mt="sm">
            {asamalar.map((a) => (
              <Checkbox key={a} value={a} label={asamaEtiketi[a]} />
            ))}
          </Stack>
        </Checkbox.Group>
        <Group justify="flex-end">
          <Button
            variant="gold"
            disabled={!secili.length}
            loading={kaydet.isPending}
            onClick={() =>
              kaydet.mutate(
                asamalar.filter((a) => secili.includes(a)),
                {
                  onSuccess: () => {
                    basariBildir('Onay aşamaları kaydedildi.')
                    onKapat()
                  },
                },
              )
            }
          >
            Kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}

function FiyatFarkiModali({ sozlesme: s, onKapat }: { sozlesme: Sozlesme; onKapat: () => void }) {
  const kaydet = useFiyatFarkiKaydet(s.id)
  const [temelAy, setTemelAy] = useState<string | null>(s.fiyatFarki?.temelAy ?? null)
  const [b, setB] = useState<number | string>(s.fiyatFarki?.bKatsayisi ?? 0.9)
  const [satirlar, setSatirlar] = useState(() =>
    girdiGruplari.map((g) => {
      const var_ = s.fiyatFarki?.bilesenler.find((x) => x.grup === g.grup)
      return { ...g, agirlik: (var_?.agirlik ?? '') as number | string, kod: var_?.endeksKodu ?? g.varsayilanEndeks }
    }),
  )
  const kullanilan = satirlar.filter((x) => Number(x.agirlik) > 0)
  const toplam = Math.round(kullanilan.reduce((t, x) => t + Number(x.agirlik), 0) * 10000) / 10000
  const kapat = () => {
    basariBildir('Fiyat farkı ayarı kaydedildi.')
    onKapat()
  }

  return (
    <Modal opened onClose={onKapat} title="Fiyat farkı katsayıları" size="lg">
      <Stack>
        <Text size="sm" c="dimmed">
          Katsayıları ihale dokümanındaki tablodan aynen girin. Toplamları 1 olmalı. Endeksler, Endeksler sayfasındaki kodla eşleşir.
        </Text>
        <SimpleGrid cols={2}>
          <MonthPickerInput label="Temel endeks ayı" description="İhale (son teklif) ayı" valueFormat="MM.YYYY" value={temelAy} onChange={setTemelAy} />
          <NumberInput label="B katsayısı" description="Esaslarda 0,90" min={0} max={1} decimalScale={2} decimalSeparator="," value={b} onChange={setB} />
        </SimpleGrid>
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Girdi</Table.Th>
              <Table.Th w={110}>Katsayı</Table.Th>
              <Table.Th w={160}>Endeks kodu</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {satirlar.map((x, i) => (
              <Table.Tr key={x.grup}>
                <Table.Td>
                  <b>{x.sembol}</b> — {x.etiket}
                </Table.Td>
                <Table.Td>
                  <NumberInput
                    size="xs"
                    aria-label={`${x.etiket} katsayısı`}
                    hideControls
                    min={0}
                    max={1}
                    decimalScale={4}
                    decimalSeparator=","
                    value={x.agirlik}
                    onChange={(v) => setSatirlar((o) => o.map((y, j) => (i === j ? { ...y, agirlik: v } : y)))}
                  />
                </Table.Td>
                <Table.Td>
                  <TextInput
                    size="xs"
                    aria-label={`${x.etiket} endeks kodu`}
                    value={x.kod}
                    onChange={(e) => {
                      const kod = e.currentTarget.value
                      setSatirlar((o) => o.map((y, j) => (i === j ? { ...y, kod } : y)))
                    }}
                  />
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
        <Group justify="space-between">
          <Text size="sm" fw={600} c={toplam === 1 ? undefined : 'red'}>
            Toplam: {toplam.toLocaleString('tr-TR', { maximumFractionDigits: 4 })}
          </Text>
          <Group gap="xs">
            {s.fiyatFarki && (
              <Button variant="subtle" color="red" loading={kaydet.isPending} onClick={() => kaydet.mutate(null, { onSuccess: kapat })}>
                Fiyat farkını kaldır
              </Button>
            )}
            <Button
              variant="gold"
              disabled={toplam !== 1 || !temelAy || kullanilan.some((x) => !x.kod.trim())}
              loading={kaydet.isPending}
              onClick={() =>
                kaydet.mutate(
                  {
                    temelAy: temelAy!,
                    bKatsayisi: Number(b),
                    bilesenler: kullanilan.map((x) => ({ grup: x.grup, endeksKodu: x.kod.trim(), agirlik: Number(x.agirlik) })),
                  },
                  { onSuccess: kapat },
                )
              }
            >
              Kaydet
            </Button>
          </Group>
        </Group>
      </Stack>
    </Modal>
  )
}

function IsProgramiModali({ sozlesme: s, onKapat }: { sozlesme: Sozlesme; onKapat: () => void }) {
  const kaydet = useIsProgramiKaydet(s.id)
  const [aylar, setAylar] = useState<{ ay: string; tutar: number | string }[]>(s.isProgrami)
  const [ay, setAy] = useState<string | null>(null)
  const [sure, setSure] = useState<number | string>(6)
  const toplam = aylar.reduce((t, a) => t + (Number(a.tutar) || 0), 0)

  /** Bedeli aylara eşit böler; kuruş farkı son aya kalır. */
  const dagit = () => {
    const n = Number(sure)
    const pay = Math.floor((s.sozlesmeBedeli / n) * 100) / 100
    setAylar(
      Array.from({ length: n }, (_, i) => ({
        ay: dayjs(ay).startOf('month').add(i, 'month').format('YYYY-MM-DD'),
        tutar: i === n - 1 ? Math.round((s.sozlesmeBedeli - pay * (n - 1)) * 100) / 100 : pay,
      })),
    )
  }

  return (
    <Modal opened onClose={onKapat} title="İş programı (aylık ödenek)">
      <Stack>
        <Group align="flex-end" gap="xs">
          <MonthPickerInput label="Başlangıç ayı" valueFormat="MM.YYYY" value={ay} onChange={setAy} style={{ flex: 1 }} />
          <NumberInput label="Süre (ay)" w={100} min={1} max={120} allowDecimal={false} value={sure} onChange={setSure} />
          <Button variant="light" disabled={!ay || !(Number(sure) >= 1) || !s.sozlesmeBedeli} onClick={dagit}>
            Bedeli eşit dağıt
          </Button>
        </Group>
        {aylar.map((a, i) => (
          <Group key={a.ay} gap="xs">
            <Text w={80} size="sm" fw={600}>
              {formatAy(a.ay)}
            </Text>
            <NumberInput
              style={{ flex: 1 }}
              size="xs"
              aria-label={`${formatAy(a.ay)} tutarı`}
              hideControls
              min={0}
              decimalScale={2}
              thousandSeparator="."
              decimalSeparator=","
              value={a.tutar}
              onChange={(v) => setAylar((o) => o.map((x, j) => (i === j ? { ...x, tutar: v } : x)))}
            />
            <ActionIcon color="red" variant="subtle" aria-label={`${formatAy(a.ay)} ayını sil`} onClick={() => setAylar((o) => o.filter((_, j) => j !== i))}>
              <IconTrash size={16} />
            </ActionIcon>
          </Group>
        ))}
        <Group justify="space-between">
          <Text size="sm" fw={600}>
            Toplam: {formatPara(toplam)}
            {aylar.length > 0 && Math.abs(toplam - s.sozlesmeBedeli) > 0.005 && ` (bedel ${formatPara(s.sozlesmeBedeli)})`}
          </Text>
          <Button
            variant="gold"
            loading={kaydet.isPending}
            onClick={() =>
              kaydet.mutate(
                aylar.map((a) => ({ ay: a.ay, tutar: Number(a.tutar) || 0 })),
                {
                  onSuccess: () => {
                    basariBildir('İş programı kaydedildi.')
                    onKapat()
                  },
                },
              )
            }
          >
            Kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
