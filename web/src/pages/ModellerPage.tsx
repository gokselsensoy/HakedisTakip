import { ActionIcon, Alert, Button, FileInput, Group, Modal, Paper, Select, Stack, Table, Text, TextInput, Title, Tooltip } from '@mantine/core'
import { modals } from '@mantine/modals'
import { IconCube, IconGitCompare, IconPlus, IconRefresh, IconTrash, IconUpload } from '@tabler/icons-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useProjeler } from '../api/hooks'
import { useModeller, useModelOlustur, useModelSil, useRevizyonSil, useRevizyonYukle, useYenidenOku } from '../api/takeoff'
import type { IfcModeli, Revizyon } from '../api/types'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { formatBoyut, formatZaman } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { revizyonDurumEtiketi } from '../lib/takeoff'

export function ModellerPage() {
  const sorgu = useModeller()
  const duzenleyebilir = useYetki('ManageContracts')
  const [yeniAcik, setYeniAcik] = useState(false)

  return (
    <>
      <SayfaBasligi
        baslik="Modeller"
        aciklama="IFC modelinden poz bazında metraj ve revizyonlar arası maliyet farkı"
        sag={
          <>
            <Button component={Link} to="/esleme" variant="default">
              Eşleme ve ölçü kuralları
            </Button>
            {duzenleyebilir && (
              <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={() => setYeniAcik(true)}>
                Yeni model
              </Button>
            )}
          </>
        }
      />
      <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
        {sorgu.data?.length ? (
          <Stack gap="lg">
            {sorgu.data.map((m) => (
              <ModelKarti key={m.id} model={m} duzenleyebilir={duzenleyebilir} />
            ))}
          </Stack>
        ) : (
          <Paper withBorder p="md">
            <BosDurum>Henüz model yok. Bir projeye model ekleyip ilk IFC dosyasını yükleyin.</BosDurum>
          </Paper>
        )}
      </SorguDurumu>
      {yeniAcik && <YeniModelModal onKapat={() => setYeniAcik(false)} />}
    </>
  )
}

function ModelKarti({ model: m, duzenleyebilir }: { model: IfcModeli; duzenleyebilir: boolean }) {
  const [yukleAcik, setYukleAcik] = useState(false)
  const modelSil = useModelSil()
  const revizyonSil = useRevizyonSil()
  const yenidenOku = useYenidenOku()
  const onayli = m.revisions.some((r) => r.approval)

  const silIste = (baslik: string, metin: string, sil: () => void) =>
    modals.openConfirmModal({
      title: baslik,
      children: <Text size="sm">{metin}</Text>,
      labels: { confirm: 'Sil', cancel: 'Vazgeç' },
      confirmProps: { color: 'red' },
      onConfirm: sil,
    })

  /** Karşılaştırma için varsayılan: kendisinden önceki okunmuş son revizyon. */
  const onceki = (r: Revizyon) => m.revisions.find((x) => x.number < r.number && x.status === 'Ready')

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <div>
          <Title order={4} className="hk-section-title">
            {m.name}
          </Title>
          <Text size="sm" c="dimmed">
            {m.projectName}
          </Text>
        </div>
        {duzenleyebilir && (
          <Group gap="xs">
            <Button variant="light" leftSection={<IconUpload size={16} />} onClick={() => setYukleAcik(true)}>
              Revizyon yükle
            </Button>
            {!onayli && (
              <ActionIcon
                color="red"
                variant="subtle"
                size="lg"
                aria-label={`${m.name} modelini sil`}
                loading={modelSil.isPending}
                onClick={() => silIste(`${m.name} silinsin mi?`, 'Modelin bütün revizyonları ve dosyaları silinir. Geri alınamaz.', () => modelSil.mutate(m.id))}
              >
                <IconTrash size={18} />
              </ActionIcon>
            )}
          </Group>
        )}
      </Group>
      {m.revisions.length ? (
        <Table.ScrollContainer minWidth={620}>
          <Table>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Revizyon</Table.Th>
                <Table.Th>Dosya</Table.Th>
                <Table.Th>Durum</Table.Th>
                <Table.Th ta="right">Hazırlık</Table.Th>
                <Table.Th />
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {m.revisions.map((r) => (
                <Table.Tr key={r.id}>
                  <Table.Td>
                    <Text fw={600}>{r.label}</Text>
                    <Text size="xs" c="dimmed">
                      {formatZaman(r.createdAt)}
                    </Text>
                  </Table.Td>
                  <Table.Td>
                    {r.fileName}
                    <Text size="xs" c="dimmed">
                      {formatBoyut(r.size)}
                      {r.ifcSchema && ` · ${r.ifcSchema} · ${r.elementCount} eleman`}
                    </Text>
                  </Table.Td>
                  <Table.Td>
                    <span className={`hk-tag ${r.approval ? 'onayli' : r.status === 'Ready' ? 'taslak' : 'bekliyor'}`}>
                      {r.approval ? 'Onaylandı' : revizyonDurumEtiketi[r.status]}
                    </span>
                    {r.error && (
                      <Text size="xs" c="red" mt={4}>
                        {r.error}
                      </Text>
                    )}
                  </Table.Td>
                  <Table.Td ta="right">{r.readiness?.score != null && `${r.readiness.score}/100`}</Table.Td>
                  <Table.Td>
                    <Group gap={4} justify="flex-end" wrap="nowrap">
                      {r.status === 'Ready' && (
                        <>
                          <Button component={Link} to={`/modeller/${r.id}`} size="compact-sm" variant="light" leftSection={<IconCube size={14} />}>
                            Metraj
                          </Button>
                          {onceki(r) && (
                            <Button component={Link} to={`/modeller/${r.id}/fark?baz=${onceki(r)!.id}`} size="compact-sm" variant="light" leftSection={<IconGitCompare size={14} />}>
                              Fark
                            </Button>
                          )}
                        </>
                      )}
                      {duzenleyebilir && !r.approval && (
                        <>
                          {(r.status === 'Ready' || r.status === 'Failed') && (
                            <Tooltip label="Yeniden oku">
                              <ActionIcon variant="subtle" aria-label={`${r.label} yeniden oku`} loading={yenidenOku.isPending && yenidenOku.variables === r.id} onClick={() => yenidenOku.mutate(r.id)}>
                                <IconRefresh size={16} />
                              </ActionIcon>
                            </Tooltip>
                          )}
                          <ActionIcon
                            color="red"
                            variant="subtle"
                            aria-label={`${r.label} sil`}
                            loading={revizyonSil.isPending && revizyonSil.variables === r.id}
                            onClick={() => silIste(`${r.label} silinsin mi?`, 'Dosya ve okunan elemanlar silinir. Geri alınamaz.', () => revizyonSil.mutate(r.id))}
                          >
                            <IconTrash size={16} />
                          </ActionIcon>
                        </>
                      )}
                    </Group>
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      ) : (
        <Text size="sm" c="dimmed">
          Henüz revizyon yüklenmedi.
        </Text>
      )}
      {yukleAcik && <RevizyonYukleModal model={m} onKapat={() => setYukleAcik(false)} />}
    </Paper>
  )
}

function YeniModelModal({ onKapat }: { onKapat: () => void }) {
  const projeler = useProjeler(1, undefined, 100)
  const olustur = useModelOlustur()
  const [proje, setProje] = useState<string | null>(null)
  const [ad, setAd] = useState('')
  return (
    <Modal opened onClose={onKapat} title="Yeni model">
      <form
        onSubmit={(e) => {
          e.preventDefault()
          olustur.mutate({ projectId: proje!, name: ad.trim() }, { onSuccess: onKapat })
        }}
      >
        <Stack>
          <Select label="Proje" searchable data={projeler.data?.items.map((p) => ({ value: p.id, label: `${p.code} — ${p.name}` })) ?? []} value={proje} onChange={setProje} />
          <TextInput label="Model adı" placeholder="Statik model" maxLength={200} value={ad} onChange={(e) => setAd(e.currentTarget.value)} />
          <Button type="submit" variant="gold" disabled={!proje || !ad.trim()} loading={olustur.isPending}>
            Oluştur
          </Button>
        </Stack>
      </form>
    </Modal>
  )
}

function RevizyonYukleModal({ model, onKapat }: { model: IfcModeli; onKapat: () => void }) {
  const yukle = useRevizyonYukle(model.id)
  const [etiket, setEtiket] = useState(`Rev ${String.fromCharCode(65 + Math.min(model.revisions[0]?.number ?? 0, 25))}`)
  const [dosya, setDosya] = useState<File | null>(null)
  return (
    <Modal opened onClose={onKapat} title={`${model.name} — revizyon yükle`}>
      <form
        onSubmit={(e) => {
          e.preventDefault()
          yukle.mutate(
            { label: etiket.trim(), file: dosya! },
            {
              onSuccess: () => {
                basariBildir('Dosya yüklendi; okunması bitince metraj görünecek.')
                onKapat()
              },
            },
          )
        }}
      >
        <Stack>
          <TextInput label="Revizyon adı" maxLength={50} value={etiket} onChange={(e) => setEtiket(e.currentTarget.value)} />
          <FileInput label="IFC dosyası" description="IFC2x3 veya IFC4, en fazla 100 MB" accept=".ifc" placeholder="Dosya seçin" value={dosya} onChange={setDosya} />
          <Alert color="olive" p="xs">
            <Text size="sm">
              Revit’te “Export base quantities” açık olsun. Revizyonların eşleşmesi için aynı Revit dosyasından dışa aktarın; ArchiCAD’de “Keep ARCHICAD IFC ID” seçili olmalı.
            </Text>
          </Alert>
          <Button type="submit" variant="gold" disabled={!dosya || !etiket.trim()} loading={yukle.isPending}>
            Yükle
          </Button>
        </Stack>
      </form>
    </Modal>
  )
}
