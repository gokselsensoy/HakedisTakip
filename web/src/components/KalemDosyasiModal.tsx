import { Alert, Button, FileInput, Group, Modal, Select, SimpleGrid, Stack, Table, Text } from '@mantine/core'
import { useState } from 'react'
import { useKalemDosyasiOnizle, useKalemleriTopluEkle } from '../api/hooks'
import { basariBildir } from '../lib/bildirim'
import { formatMiktar, formatPara } from '../lib/format'

const alanlar: { alan: string; etiket: string }[] = [
  { alan: 'pozNo', etiket: 'Poz no' },
  { alan: 'tanim', etiket: 'Tanım' },
  { alan: 'birim', etiket: 'Birim' },
  { alan: 'miktar', etiket: 'Miktar' },
  { alan: 'birimFiyat', etiket: 'Birim fiyat' },
]

/** Birim fiyat cetvelini Excel/CSV'den alır: önce önizleme, onaydan sonra kayıt. */
export function KalemDosyasiModal({ sozlesmeId, onKapat }: { sozlesmeId: string; onKapat: () => void }) {
  const onizle = useKalemDosyasiOnizle(sozlesmeId)
  const ekle = useKalemleriTopluEkle(sozlesmeId)
  const [file, setFile] = useState<File | null>(null)
  const veri = onizle.data
  const gecerli = veri?.satirlar.filter((s) => !s.hata) ?? []

  return (
    <Modal opened onClose={onKapat} size="xl" title="Birim fiyat cetvelini dosyadan al">
      <Stack>
        <FileInput
          label="Dosya"
          placeholder="Cetvel.xlsx"
          description="Excel veya CSV. Başlık satırı ilk 20 satırda aranır."
          accept=".xlsx,.csv"
          value={file}
          onChange={(f) => {
            setFile(f)
            onizle.reset()
            if (f) onizle.mutate({ file: f, eslesme: {} })
          }}
        />
        {veri && (
          <>
            <SimpleGrid cols={{ base: 2, sm: 5 }}>
              {alanlar.map(({ alan, etiket }) => (
                <Select
                  key={alan}
                  label={`${etiket} sütunu`}
                  placeholder="Seçin"
                  size="xs"
                  data={[...new Set(veri.basliklar.filter(Boolean))]}
                  value={veri.eslesme[alan]}
                  error={!veri.eslesme[alan] && 'Bulunamadı'}
                  disabled={onizle.isPending}
                  onChange={(v) => onizle.mutate({ file: file!, eslesme: { ...veri.eslesme, [alan]: v } })}
                />
              ))}
            </SimpleGrid>
            {veri.hataliSatirSayisi > 0 && (
              <Alert color="gold">
                {veri.hataliSatirSayisi} satır okunamadı ve alınmayacak. Hataları tabloda görebilirsiniz.
              </Alert>
            )}
            <Table.ScrollContainer minWidth={700} mah={360}>
              <Table stickyHeader>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Satır</Table.Th>
                    <Table.Th>Poz no</Table.Th>
                    <Table.Th>Tanım</Table.Th>
                    <Table.Th>Birim</Table.Th>
                    <Table.Th ta="right">Miktar</Table.Th>
                    <Table.Th ta="right">Birim fiyat</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {veri.satirlar.map((s) => (
                    <Table.Tr key={s.satirNo}>
                      <Table.Td>{s.satirNo}</Table.Td>
                      <Table.Td>{s.pozNo}</Table.Td>
                      <Table.Td>
                        {s.tanim}
                        {s.hata && (
                          <Text size="xs" c="red">
                            {s.hata}
                          </Text>
                        )}
                      </Table.Td>
                      <Table.Td>{s.birim}</Table.Td>
                      <Table.Td ta="right">{s.miktar !== null && formatMiktar(s.miktar)}</Table.Td>
                      <Table.Td ta="right">{s.birimFiyat !== null && formatPara(s.birimFiyat)}</Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
            <Group justify="flex-end">
              <Button
                variant="gold"
                disabled={!gecerli.length}
                loading={ekle.isPending || onizle.isPending}
                onClick={() =>
                  ekle.mutate(
                    gecerli.map(({ pozNo, tanim, birim, miktar, birimFiyat }) => ({ pozNo, tanim, birim, miktar: miktar!, birimFiyat: birimFiyat! })),
                    {
                      onSuccess: () => {
                        basariBildir(`${gecerli.length} kalem eklendi.`)
                        onKapat()
                      },
                    },
                  )
                }
              >
                {gecerli.length} kalemi ekle
              </Button>
            </Group>
          </>
        )}
      </Stack>
    </Modal>
  )
}
