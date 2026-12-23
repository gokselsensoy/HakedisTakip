import { ActionIcon, Button, FileButton, Group, NumberInput, Paper, Select, Table, Text, TextInput } from '@mantine/core'
import { MonthPickerInput } from '@mantine/dates'
import { IconPlus, IconTrash, IconUpload } from '@tabler/icons-react'
import { useState } from 'react'
import { useEndeksKaydet, useEndeksler, useEndeksSil, useEndeksYukle } from '../api/hooks'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { formatAy } from '../lib/format'
import { useYetki } from '../lib/oturum'

const degerBicimi = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 6 })

export function EndekslerPage() {
  const sorgu = useEndeksler()
  const kaydet = useEndeksKaydet()
  const yukle = useEndeksYukle()
  const sil = useEndeksSil()
  const duzenleyebilir = useYetki('ManageContracts')
  const [suzgec, setSuzgec] = useState<string | null>(null)
  const [kod, setKod] = useState('')
  const [ay, setAy] = useState<string | null>(null)
  const [deger, setDeger] = useState<number | string>('')

  const kodlar = [...new Set(sorgu.data?.map((e) => e.kod))].sort()
  const satirlar = (sorgu.data ?? []).filter((e) => !suzgec || e.kod === suzgec).toSorted((a, b) => b.ay.localeCompare(a.ay) || a.kod.localeCompare(b.kod))

  return (
    <>
      <SayfaBasligi
        baslik="Endeksler"
        aciklama="Fiyat farkında kullanılan aylık TÜİK endeksleri"
        sag={
          duzenleyebilir && (
            <FileButton accept=".xlsx,.csv" onChange={(f) => f && yukle.mutate(f, { onSuccess: (n) => basariBildir(`${n} endeks değeri kaydedildi.`) })}>
              {(props) => (
                <Button {...props} variant="gold" leftSection={<IconUpload size={16} />} loading={yukle.isPending}>
                  Dosyadan yükle
                </Button>
              )}
            </FileButton>
          )
        }
      />
      <Paper withBorder p="md">
        <Text size="sm" c="dimmed" mb="sm">
          Dosyada Endeks Kodu, Ay ve Değer sütunları olmalı. Aynı kod ve ay yeniden girilirse değer güncellenir; onaylı hakedişler değişmez.
        </Text>
        {duzenleyebilir && (
          <form
            onSubmit={(e) => {
              e.preventDefault()
              kaydet.mutate([{ kod: kod.trim(), ay: ay!, deger: Number(deger) }], {
                onSuccess: () => {
                  setDeger('')
                  basariBildir('Endeks kaydedildi.')
                },
              })
            }}
          >
            <Group align="flex-end" gap="xs" mb="md">
              <TextInput label="Endeks kodu" placeholder="YIUFE-24" value={kod} onChange={(e) => setKod(e.currentTarget.value)} />
              <MonthPickerInput label="Ay" placeholder="AA.YYYY" w={130} valueFormat="MM.YYYY" value={ay} onChange={setAy} />
              <NumberInput label="Değer" w={140} hideControls min={0} decimalScale={6} thousandSeparator="." decimalSeparator="," value={deger} onChange={setDeger} />
              <Button type="submit" variant="light" leftSection={<IconPlus size={16} />} disabled={!kod.trim() || !ay || !(Number(deger) > 0)} loading={kaydet.isPending}>
                Kaydet
              </Button>
            </Group>
          </form>
        )}
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.length ? (
            <>
              <Select placeholder="Tüm endeksler" aria-label="Endekse göre süz" clearable w={200} mb="sm" data={kodlar} value={suzgec} onChange={setSuzgec} />
              <Table>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Ay</Table.Th>
                    <Table.Th>Endeks</Table.Th>
                    <Table.Th ta="right">Değer</Table.Th>
                    {duzenleyebilir && <Table.Th w={40} />}
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {satirlar.map((e) => (
                    <Table.Tr key={e.id}>
                      <Table.Td>{formatAy(e.ay)}</Table.Td>
                      <Table.Td fw={600}>{e.kod}</Table.Td>
                      <Table.Td ta="right">{degerBicimi.format(e.deger)}</Table.Td>
                      {duzenleyebilir && (
                        <Table.Td>
                          <ActionIcon color="red" variant="subtle" aria-label={`${e.kod} ${formatAy(e.ay)} değerini sil`} loading={sil.isPending && sil.variables === e.id} onClick={() => sil.mutate(e.id)}>
                            <IconTrash size={16} />
                          </ActionIcon>
                        </Table.Td>
                      )}
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </>
          ) : (
            <BosDurum>Henüz endeks girilmedi.</BosDurum>
          )}
        </SorguDurumu>
      </Paper>
    </>
  )
}
