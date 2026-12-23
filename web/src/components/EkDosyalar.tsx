import { ActionIcon, Anchor, Button, FileButton, Group, Paper, Select, Table, Text, Title, Tooltip } from '@mantine/core'
import { IconPaperclip, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { dosyaIndir } from '../api/client'
import { useEkDosyaSil, useEkDosyaYukle } from '../api/hooks'
import type { EkDosyaTuru, Hakedis } from '../api/types'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { ekDosyaTuruEtiketi, formatBoyut, formatZaman, kesintiTuruEtiketi } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { BosDurum } from './Ortak'

const turler = (Object.keys(ekDosyaTuruEtiketi) as EkDosyaTuru[]).map((t) => ({ value: t, label: ekDosyaTuruEtiketi[t] }))

export function EkDosyalar({ hakedis: h }: { hakedis: Hakedis }) {
  const duzenlenebilir = useYetki('AttachFiles') && h.durum === 'Taslak'
  const yukle = useEkDosyaYukle(h.id)
  const sil = useEkDosyaSil(h.id)
  const [tur, setTur] = useState<EkDosyaTuru>('Atasman')
  const [ilgili, setIlgili] = useState<string | null>(null)

  const kalemler = h.kalemler.map((k) => ({ value: k.id, label: `${k.pozNo} — ${k.tanim}` }))
  const kesintiler = h.kesintiler.map((k) => ({ value: k.id, label: `${kesintiTuruEtiketi[k.tur]}: ${k.aciklama}` }))
  const ilgiliAdi = (id: string | null) => [...kalemler, ...kesintiler].find((x) => x.value === id)?.label

  return (
    <Paper withBorder p="md">
      <Title order={4} className="hk-section-title">
        Ek dosyalar
      </Title>
      <Text size="sm" c="dimmed" mb="sm">
        Ataşman, tutanak ve faturalar. PDF, resim, Excel, Word, DWG veya ZIP; en fazla 20 MB.
      </Text>
      {duzenlenebilir && (
        <Group gap="xs" mb="sm" align="flex-end">
          <Select
            label="Tür"
            w={160}
            data={turler}
            allowDeselect={false}
            value={tur}
            onChange={(v) => {
              setTur(v as EkDosyaTuru)
              setIlgili(null)
            }}
          />
          {tur !== 'Diger' && (
            <Select
              label={tur === 'Atasman' ? 'İlgili kalem' : 'İlgili kesinti'}
              placeholder="İsteğe bağlı"
              clearable
              searchable
              style={{ flex: 1, minWidth: 200 }}
              data={tur === 'Atasman' ? kalemler : kesintiler}
              value={ilgili}
              onChange={setIlgili}
            />
          )}
          <FileButton
            accept=".pdf,.jpg,.jpeg,.png,.webp,.xlsx,.docx,.dwg,.zip"
            onChange={(file) =>
              file &&
              yukle.mutate(
                { file, tur, kalemId: tur === 'Atasman' ? ilgili : null, kesintiId: tur === 'Tutanak' ? ilgili : null },
                { onSuccess: () => basariBildir('Dosya eklendi.') },
              )
            }
          >
            {(props) => (
              <Button {...props} variant="light" leftSection={<IconPaperclip size={16} />} loading={yukle.isPending}>
                Dosya ekle
              </Button>
            )}
          </FileButton>
        </Group>
      )}
      {h.ekDosyalar.length ? (
        <Table>
          <Table.Tbody>
            {h.ekDosyalar.map((d) => (
              <Table.Tr key={d.id}>
                <Table.Td>
                  <Anchor component="button" type="button" size="sm" fw={600} onClick={() => dosyaIndir(`/hakedisler/${h.id}/dosyalar/${d.id}`, d.ad).catch(hataBildir)}>
                    {d.ad}
                  </Anchor>
                  <Text size="xs" c="dimmed">
                    {ekDosyaTuruEtiketi[d.tur]}
                    {ilgiliAdi(d.hakedisKalemiId ?? d.kesintiId) && ` · ${ilgiliAdi(d.hakedisKalemiId ?? d.kesintiId)}`}
                  </Text>
                </Table.Td>
                <Table.Td>
                  <Tooltip label={`SHA-256: ${d.sha256}`} multiline maw={420}>
                    <Text size="sm">
                      {formatBoyut(d.boyut)} · {formatZaman(d.tarih)}
                    </Text>
                  </Tooltip>
                </Table.Td>
                {duzenlenebilir && (
                  <Table.Td w={40}>
                    <ActionIcon
                      color="red"
                      variant="subtle"
                      aria-label={`${d.ad} dosyasını sil`}
                      onClick={() => sil.mutate(d.id)}
                      loading={sil.isPending && sil.variables === d.id}
                    >
                      <IconTrash size={16} />
                    </ActionIcon>
                  </Table.Td>
                )}
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      ) : (
        <BosDurum>Ek dosya yok.</BosDurum>
      )}
    </Paper>
  )
}
