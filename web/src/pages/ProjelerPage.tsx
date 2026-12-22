import { Button, Group, Modal, Pagination, Paper, Stack, Table, TextInput } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useDebouncedValue, useDisclosure } from '@mantine/hooks'
import { IconPlus, IconSearch } from '@tabler/icons-react'
import { useState } from 'react'
import { useProjeler, useProjeOlustur, type YeniProje } from '../api/hooks'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'

export function ProjelerPage() {
  const duzenleyebilir = useYetki('ManageContracts')
  const [sayfa, setSayfa] = useState(1)
  const [arama, setArama] = useState('')
  const [aramaGecikmeli] = useDebouncedValue(arama, 300)
  const sorgu = useProjeler(sayfa, aramaGecikmeli)
  const [modalAcik, modal] = useDisclosure()

  return (
    <>
      <SayfaBasligi
        baslik="Projeler"
        aciklama="Şantiyeler / inşaat projeleri"
        sag={
          duzenleyebilir && (
            <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={modal.open}>
              Yeni proje
            </Button>
          )
        }
      />

      <Paper withBorder p="md">
        <TextInput
          placeholder="Kod veya ada göre ara"
          leftSection={<IconSearch size={16} />}
          value={arama}
          onChange={(e) => {
            setArama(e.currentTarget.value)
            setSayfa(1)
          }}
          mb="md"
          maw={320}
        />
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.items.length ? (
            <Table highlightOnHover>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Kod</Table.Th>
                  <Table.Th>Proje adı</Table.Th>
                  <Table.Th>Konum</Table.Th>
                  <Table.Th>Başlangıç</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {sorgu.data.items.map((p) => (
                  <Table.Tr key={p.id}>
                    <Table.Td fw={600}>{p.code}</Table.Td>
                    <Table.Td>{p.name}</Table.Td>
                    <Table.Td>{p.location ?? '—'}</Table.Td>
                    <Table.Td>{formatTarih(p.startDate)}</Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          ) : (
            <BosDurum>Henüz proje yok.</BosDurum>
          )}
          {(sorgu.data?.totalPages ?? 0) > 1 && (
            <Group justify="center" mt="md">
              <Pagination value={sayfa} onChange={setSayfa} total={sorgu.data!.totalPages} />
            </Group>
          )}
        </SorguDurumu>
      </Paper>

      <Modal opened={modalAcik} onClose={modal.close} title="Yeni proje">
        <ProjeFormu onKaydedildi={modal.close} />
      </Modal>
    </>
  )
}

function ProjeFormu({ onKaydedildi }: { onKaydedildi: () => void }) {
  const olustur = useProjeOlustur()
  const form = useForm<YeniProje>({
    initialValues: { code: '', name: '', location: null, startDate: null },
    validate: {
      code: (v) => (v.trim() ? null : 'Proje kodu zorunludur'),
      name: (v) => (v.trim() ? null : 'Proje adı zorunludur'),
    },
  })

  return (
    <form
      onSubmit={form.onSubmit((degerler) =>
        olustur.mutate(
          { ...degerler, location: degerler.location?.trim() || null },
          {
            onSuccess: () => {
              basariBildir('Proje oluşturuldu.')
              onKaydedildi()
            },
          },
        ),
      )}
    >
      <Stack>
        <TextInput label="Proje kodu" placeholder="KADIKOY-01" withAsterisk {...form.getInputProps('code')} />
        <TextInput label="Proje adı" placeholder="Kadıköy Konut Projesi" withAsterisk {...form.getInputProps('name')} />
        <TextInput label="Konum" placeholder="İstanbul / Kadıköy" {...form.getInputProps('location')} value={form.values.location ?? ''} />
        <DateInput label="Başlangıç tarihi" valueFormat="DD.MM.YYYY" clearable {...form.getInputProps('startDate')} />
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={olustur.isPending}>
            Kaydet
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
