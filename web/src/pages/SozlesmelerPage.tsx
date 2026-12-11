import { Button, Group, Modal, NumberInput, Pagination, Paper, Select, SimpleGrid, Stack, Table, TextInput } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useDisclosure } from '@mantine/hooks'
import { IconPlus } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useProjeler, useSozlesmeler, useSozlesmeOlustur, useTaseronlar } from '../api/hooks'
import { BosDurum, SayfaBasligi, SorguDurumu, SozlesmeDurumRozeti } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { formatPara, formatTarih } from '../lib/format'

export function SozlesmelerPage() {
  const navigate = useNavigate()
  const [sayfa, setSayfa] = useState(1)
  const [projeId, setProjeId] = useState<string | null>(null)
  const sorgu = useSozlesmeler(sayfa, projeId)
  const projeler = useProjeler(1, undefined, 100)
  const [modalAcik, modal] = useDisclosure()

  const projeAdi = (id: string) => projeler.data?.items.find((p) => p.id === id)?.ad ?? '—'

  return (
    <>
      <SayfaBasligi
        baslik="Sözleşmeler"
        aciklama="Taşeron sözleşmeleri ve hakedişleri. Hakedişleri görmek için bir sözleşme seçin."
        sag={
          <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={modal.open}>
            Yeni sözleşme
          </Button>
        }
      />

      <Paper withBorder p="md">
        <Select
          placeholder="Tüm projeler"
          data={projeler.data?.items.map((p) => ({ value: p.id, label: `${p.kod} — ${p.ad}` })) ?? []}
          value={projeId}
          onChange={(v) => {
            setProjeId(v)
            setSayfa(1)
          }}
          clearable
          searchable
          mb="md"
          maw={360}
        />
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.items.length ? (
            <Table highlightOnHover>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Sözleşme no</Table.Th>
                  <Table.Th>Konu</Table.Th>
                  <Table.Th>Proje</Table.Th>
                  <Table.Th>Taşeron</Table.Th>
                  <Table.Th>Tarih</Table.Th>
                  <Table.Th ta="right">Sözleşme bedeli</Table.Th>
                  <Table.Th>Durum</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {sorgu.data.items.map((s) => (
                  <Table.Tr key={s.id} style={{ cursor: 'pointer' }} onClick={() => navigate(`/sozlesmeler/${s.id}`)}>
                    <Table.Td fw={600}>{s.sozlesmeNo}</Table.Td>
                    <Table.Td>{s.konu}</Table.Td>
                    <Table.Td>{projeAdi(s.projeId)}</Table.Td>
                    <Table.Td>{s.taseronUnvani}</Table.Td>
                    <Table.Td>{formatTarih(s.sozlesmeTarihi)}</Table.Td>
                    <Table.Td ta="right">{formatPara(s.sozlesmeBedeli)}</Table.Td>
                    <Table.Td>
                      <SozlesmeDurumRozeti durum={s.durum} />
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          ) : (
            <BosDurum>Henüz sözleşme yok.</BosDurum>
          )}
          {(sorgu.data?.totalPages ?? 0) > 1 && (
            <Group justify="center" mt="md">
              <Pagination value={sayfa} onChange={setSayfa} total={sorgu.data!.totalPages} />
            </Group>
          )}
        </SorguDurumu>
      </Paper>

      <Modal opened={modalAcik} onClose={modal.close} title="Yeni sözleşme" size="lg">
        <SozlesmeFormu
          onKaydedildi={(id) => {
            modal.close()
            navigate(`/sozlesmeler/${id}`)
          }}
        />
      </Modal>
    </>
  )
}

/** Yapım işlerinde yaygın KDV tevkifat oranları (KDV'nin ne kadarının alıcı tarafından kesildiği). */
const tevkifatSecenekleri = [
  { value: '0', label: 'Tevkifat yok' },
  { value: '0.2', label: '2/10' },
  { value: '0.3', label: '3/10' },
  { value: '0.4', label: '4/10 (yapım işleri)' },
  { value: '0.5', label: '5/10' },
  { value: '0.7', label: '7/10' },
  { value: '0.9', label: '9/10' },
]

interface SozlesmeFormDegerleri {
  projeId: string | null
  taseronId: string | null
  sozlesmeNo: string
  konu: string
  sozlesmeTarihi: string | null
  kdvYuzde: number | string
  tevkifat: string
  teminatYuzde: number | string
}

function SozlesmeFormu({ onKaydedildi }: { onKaydedildi: (id: string) => void }) {
  const olustur = useSozlesmeOlustur()
  const projeler = useProjeler(1, undefined, 100)
  const taseronlar = useTaseronlar(1, undefined, 100)

  const form = useForm<SozlesmeFormDegerleri>({
    initialValues: {
      projeId: null,
      taseronId: null,
      sozlesmeNo: '',
      konu: '',
      sozlesmeTarihi: dayjs().format('YYYY-MM-DD'),
      kdvYuzde: 20,
      tevkifat: '0.4',
      teminatYuzde: 5,
    },
    validate: {
      projeId: (v) => (v ? null : 'Proje seçin'),
      taseronId: (v) => (v ? null : 'Taşeron seçin'),
      sozlesmeNo: (v) => (v.trim() ? null : 'Sözleşme no zorunludur'),
      konu: (v) => (v.trim() ? null : 'Konu zorunludur'),
      sozlesmeTarihi: (v) => (v ? null : 'Tarih seçin'),
    },
  })

  return (
    <form
      onSubmit={form.onSubmit((d) =>
        olustur.mutate(
          {
            projeId: d.projeId!,
            taseronId: d.taseronId!,
            sozlesmeNo: d.sozlesmeNo.trim(),
            konu: d.konu.trim(),
            sozlesmeTarihi: d.sozlesmeTarihi!,
            // Formda yüzde girilir, API ondalık oran bekler: %20 -> 0.20
            kdvOrani: Number(d.kdvYuzde) / 100,
            kdvTevkifatOrani: Number(d.tevkifat),
            teminatOrani: Number(d.teminatYuzde) / 100,
          },
          {
            onSuccess: (id) => {
              basariBildir('Sözleşme oluşturuldu. Şimdi iş kalemlerini ekleyin.')
              onKaydedildi(id)
            },
          },
        ),
      )}
    >
      <Stack>
        <SimpleGrid cols={2}>
          <Select
            label="Proje"
            withAsterisk
            searchable
            data={projeler.data?.items.map((p) => ({ value: p.id, label: `${p.kod} — ${p.ad}` })) ?? []}
            {...form.getInputProps('projeId')}
          />
          <Select
            label="Taşeron"
            withAsterisk
            searchable
            data={taseronlar.data?.items.map((t) => ({ value: t.id, label: t.unvan })) ?? []}
            {...form.getInputProps('taseronId')}
          />
          <TextInput label="Sözleşme no" placeholder="TS-001" withAsterisk {...form.getInputProps('sozlesmeNo')} />
          <DateInput label="Sözleşme tarihi" valueFormat="DD.MM.YYYY" withAsterisk {...form.getInputProps('sozlesmeTarihi')} />
        </SimpleGrid>
        <TextInput label="Konu" placeholder="Kaba inşaat işleri" withAsterisk {...form.getInputProps('konu')} />
        <SimpleGrid cols={3}>
          <NumberInput label="KDV oranı" prefix="%" min={0} max={100} {...form.getInputProps('kdvYuzde')} />
          <Select label="KDV tevkifatı" data={tevkifatSecenekleri} allowDeselect={false} {...form.getInputProps('tevkifat')} />
          <NumberInput
            label="Teminat kesintisi"
            description="Hakedişten tutulan güvence"
            prefix="%"
            min={0}
            max={100}
            decimalScale={2}
            {...form.getInputProps('teminatYuzde')}
          />
        </SimpleGrid>
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={olustur.isPending}>
            Sözleşmeyi oluştur
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
