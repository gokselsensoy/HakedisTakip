import { ActionIcon, Button, FileInput, Group, Modal, Pagination, Paper, Stack, Table, Text, TextInput, Title, Tooltip } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useDebouncedValue, useDisclosure } from '@mantine/hooks'
import { modals } from '@mantine/modals'
import { IconSearch, IconTrash, IconUpload } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { ApiError } from '../api/client'
import { useBirimFiyatlar, useFiyatListeleri, useFiyatListesiSil, useFiyatListesiYukle } from '../api/hooks'
import type { FiyatListesi } from '../api/types'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { formatPara, formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'

export function BirimFiyatlarPage() {
  const [sayfa, setSayfa] = useState(1)
  const [arama, setArama] = useState('')
  const [tarih, setTarih] = useState<string | null>(dayjs().format('YYYY-MM-DD'))
  const [aramaGecikmeli] = useDebouncedValue(arama, 300)
  const fiyatlar = useBirimFiyatlar(tarih, aramaGecikmeli, sayfa)
  const listeler = useFiyatListeleri()
  const duzenleyebilir = useYetki('ManageContracts')
  const [modalAcik, modal] = useDisclosure()

  return (
    <>
      <SayfaBasligi
        baslik="Birim fiyatlar"
        aciklama="Tarihli poz listeleri; her poz, seçilen tarihte geçerli son listeden gelir"
        sag={
          duzenleyebilir && (
            <Button variant="gold" leftSection={<IconUpload size={16} />} onClick={modal.open}>
              Liste yükle
            </Button>
          )
        }
      />

      <Stack gap="lg">
        <Paper withBorder p="md">
          <Title order={4} className="hk-section-title" mb="sm">
            Listeler
          </Title>
          <SorguDurumu yukleniyor={listeler.isLoading} hata={listeler.error}>
            {listeler.data?.length ? (
              <Table>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Liste</Table.Th>
                    <Table.Th>Geçerlilik başlangıcı</Table.Th>
                    <Table.Th ta="right">Poz sayısı</Table.Th>
                    {duzenleyebilir && <Table.Th />}
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {listeler.data.map((l) => (
                    <Table.Tr key={l.id}>
                      <Table.Td fw={600}>{l.name}</Table.Td>
                      <Table.Td>{formatTarih(l.validFrom)}</Table.Td>
                      <Table.Td ta="right">{l.itemCount}</Table.Td>
                      {duzenleyebilir && (
                        <Table.Td w={40}>
                          <ListeSil liste={l} />
                        </Table.Td>
                      )}
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            ) : (
              <BosDurum>Henüz birim fiyat listesi yok.</BosDurum>
            )}
          </SorguDurumu>
        </Paper>

        <Paper withBorder p="md">
          <Group mb="md" align="flex-end">
            <TextInput
              label="Poz ara"
              placeholder="Poz no veya tanım"
              leftSection={<IconSearch size={16} />}
              value={arama}
              onChange={(e) => {
                setArama(e.currentTarget.value)
                setSayfa(1)
              }}
              w={320}
            />
            <DateInput
              label="Fiyat tarihi"
              valueFormat="DD.MM.YYYY"
              value={tarih}
              onChange={(v) => {
                setTarih(v)
                setSayfa(1)
              }}
            />
          </Group>
          <SorguDurumu yukleniyor={fiyatlar.isLoading} hata={fiyatlar.error}>
            {fiyatlar.data?.items.length ? (
              <Table highlightOnHover>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Poz no</Table.Th>
                    <Table.Th>Tanım</Table.Th>
                    <Table.Th>Birim</Table.Th>
                    <Table.Th ta="right">Birim fiyat</Table.Th>
                    <Table.Th>Liste</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {fiyatlar.data.items.map((f) => (
                    <Table.Tr key={f.pozCode}>
                      <Table.Td fw={600}>{f.pozCode}</Table.Td>
                      <Table.Td>{f.description}</Table.Td>
                      <Table.Td>{f.unit}</Table.Td>
                      <Table.Td ta="right">{formatPara(f.unitPrice)}</Table.Td>
                      <Table.Td>{f.bookName}</Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            ) : (
              <BosDurum>Bu tarih ve aramayla eşleşen poz yok.</BosDurum>
            )}
            {(fiyatlar.data?.totalPages ?? 0) > 1 && (
              <Group justify="center" mt="md">
                <Pagination value={sayfa} onChange={setSayfa} total={fiyatlar.data!.totalPages} />
              </Group>
            )}
          </SorguDurumu>
        </Paper>
      </Stack>

      <Modal opened={modalAcik} onClose={modal.close} title="Birim fiyat listesi yükle">
        <ListeFormu onKaydedildi={modal.close} />
      </Modal>
    </>
  )
}

function ListeSil({ liste }: { liste: FiyatListesi }) {
  const sil = useFiyatListesiSil()
  const onay = () =>
    modals.openConfirmModal({
      title: `“${liste.name}” silinsin mi?`,
      children: <Text size="sm">Sözleşmelere daha önce eklenen kalemler ve fiyatları değişmez.</Text>,
      labels: { confirm: 'Sil', cancel: 'Vazgeç' },
      confirmProps: { color: 'red' },
      onConfirm: () => sil.mutate(liste.id, { onSuccess: () => basariBildir('Liste silindi.') }),
    })
  return (
    <Tooltip label="Listeyi sil">
      <ActionIcon color="red" variant="subtle" onClick={onay} loading={sil.isPending} aria-label="Listeyi sil">
        <IconTrash size={16} />
      </ActionIcon>
    </Tooltip>
  )
}

function ListeFormu({ onKaydedildi }: { onKaydedildi: () => void }) {
  const yukle = useFiyatListesiYukle()
  const form = useForm<{ name: string; validFrom: string | null; file: File | null }>({
    initialValues: { name: '', validFrom: null, file: null },
    validate: {
      name: (v) => (v.trim() ? null : 'Zorunlu'),
      validFrom: (v) => (v ? null : 'Zorunlu'),
      file: (v) => (v ? null : 'Dosya seçin'),
    },
  })
  const satirHatalari = yukle.error instanceof ApiError ? Object.entries(yukle.error.alanHatalari) : []

  return (
    <form
      onSubmit={form.onSubmit((d) =>
        yukle.mutate(
          { name: d.name.trim(), validFrom: d.validFrom!, file: d.file! },
          {
            onSuccess: () => {
              basariBildir('Birim fiyat listesi yüklendi.')
              onKaydedildi()
            },
          },
        ),
      )}
    >
      <Stack>
        <TextInput label="Liste adı" placeholder="2026 Temmuz birim fiyatları" withAsterisk {...form.getInputProps('name')} />
        <DateInput label="Geçerlilik başlangıcı" valueFormat="DD.MM.YYYY" withAsterisk {...form.getInputProps('validFrom')} />
        <FileInput
          label="Dosya"
          description="Excel (.xlsx) veya CSV; sütunlar: Poz No, Tanım, Birim, Birim Fiyat"
          placeholder="Dosya seçin"
          accept=".xlsx,.csv"
          withAsterisk
          clearable
          {...form.getInputProps('file')}
        />
        {satirHatalari.length > 0 && (
          <Text component="div" size="sm" c="red" mah={180} style={{ overflow: 'auto' }}>
            {satirHatalari.map(([alan, mesajlar]) => (
              <div key={alan}>
                {alan.startsWith('Satır') ? `${alan}: ` : ''}
                {mesajlar.join(' ')}
              </div>
            ))}
          </Text>
        )}
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={yukle.isPending}>
            Yükle
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
