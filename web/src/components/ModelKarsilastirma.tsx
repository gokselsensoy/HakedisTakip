import { Alert, Button, Group, NumberInput, Select, SimpleGrid, Stack, Table, Text } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { IconDownload } from '@tabler/icons-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { dosyaIndir } from '../api/client'
import { karsilastirmaSorgusu, useModelKarsilastirma } from '../api/ihale'
import { useModeller } from '../api/takeoff'
import type { Ihale, KarsilastirmaDurumu, KarsilastirmaSatiri } from '../api/types'
import { hataBildir } from '../lib/bildirim'
import { formatMiktar, formatPara, formatYuzde } from '../lib/format'
import { SorguDurumu } from './Ortak'

const durumlar: Record<KarsilastirmaDurumu, { etiket: string; sinif: string }> = {
  TenderLower: { etiket: 'Cetvelde az', sinif: 'hata' },
  TenderHigher: { etiket: 'Cetvelde fazla', sinif: 'bekliyor' },
  OnlyModel: { etiket: 'Cetvelde yok', sinif: 'hata' },
  NotComparable: { etiket: 'Karşılaştırılamadı', sinif: 'taslak' },
  Match: { etiket: 'Uyumlu', sinif: 'onayli' },
  OnlyTender: { etiket: 'Modelde yok', sinif: 'taslak' },
}

const isaretli = (deger: number, bicim: (d: number) => string) => (deger > 0 ? '+' : deger < 0 ? '−' : '') + bicim(Math.abs(deger))

/** İdarenin cetvelindeki miktarlar ile aynı projedeki IFC modellerinden çıkan metraj, poz poz. */
export function ModelKarsilastirma({ ihale }: { ihale: Ihale }) {
  const modeller = useModeller()
  /** Modelin seçilen revizyonu; null: karşılaştırmaya girmez, yoksa en son okunan revizyon. */
  const [secim, setSecim] = useState<Record<string, string | null>>({})
  const [tolerans, setTolerans] = useState<number | string>(5)
  const [oran] = useDebouncedValue(Math.min(100, Math.max(0, Number(tolerans) || 0)), 400)
  const [iniyor, setIniyor] = useState(false)

  const uygun = (modeller.data ?? [])
    .filter((m) => m.projectId === ihale.projectId)
    .map((m) => ({ ...m, hazir: m.revisions.filter((r) => r.status === 'Ready') }))
    .filter((m) => m.hazir.length)
  const revizyonlar = uygun.map((m) => (m.id in secim ? secim[m.id] : m.hazir[0].id)).filter((r) => r !== null)
  const sonuc = useModelKarsilastirma(ihale.id, revizyonlar, oran)

  if (!modeller.isLoading && !modeller.error && !uygun.length)
    return (
      <Text c="dimmed">
        Bu projede okunmuş bir IFC modeli yok. <Link to="/modeller">Modeller</Link> sayfasından “{ihale.projectName}” projesine model yükleyin.
      </Text>
    )
  return (
    <SorguDurumu yukleniyor={modeller.isLoading} hata={modeller.error}>
      <Stack>
        <Group align="flex-end">
          {uygun.map((m) => (
            <Select
              key={m.id}
              label={m.name}
              placeholder="Katma"
              clearable
              data={m.hazir.map((r) => ({ value: r.id, label: r.label }))}
              value={m.id in secim ? secim[m.id] : m.hazir[0].id}
              onChange={(r) => setSecim({ ...secim, [m.id]: r })}
            />
          ))}
          <NumberInput label="Kabul edilen fark (%)" w={170} min={0} max={100} decimalSeparator="," value={tolerans} onChange={setTolerans} />
          <Button
            variant="default"
            leftSection={<IconDownload size={16} />}
            loading={iniyor}
            disabled={!sonuc.data || !revizyonlar.length}
            onClick={() => {
              setIniyor(true)
              dosyaIndir(`/tenders/${ihale.id}/excel?${karsilastirmaSorgusu(revizyonlar, oran)}`, 'ihale-kontrol.xlsx')
                .catch(hataBildir)
                .finally(() => setIniyor(false))
            }}
          >
            Excel
          </Button>
        </Group>
        {!revizyonlar.length ? (
          <Text c="dimmed">Karşılaştırmak için en az bir model seçin.</Text>
        ) : (
          <SorguDurumu yukleniyor={sonuc.isLoading} hata={sonuc.error}>
            {sonuc.data && (
              <>
                <Ozet satirlar={sonuc.data.rows} />
                <Alert color="gray" title="Fark, cetvelin yanlış olduğunu göstermez">
                  {sonuc.data.models.map((m) => (
                    <Text key={m.revisionId} size="sm">
                      <Link to={`/modeller/${m.revisionId}`}>
                        {m.model} {m.revision}
                      </Link>
                      : {m.elementCount} elemanın {m.unmappedCount} tanesi poza bağlı değil, {m.warningCount} tanesinde uyarı var
                      {!m.hasGeometry && '; geometri hesabı yok, kalıp alanı eksik'}.
                    </Text>
                  ))}
                  <Text size="sm">Modelde çizilmeyen veya poza bağlanmayan iş, model miktarına girmez. Donatı, beton hacminden oranla hesaplanır.</Text>
                </Alert>
                <Satirlar satirlar={sonuc.data.rows} />
              </>
            )}
          </SorguDurumu>
        )}
      </Stack>
    </SorguDurumu>
  )
}

function Ozet({ satirlar }: { satirlar: KarsilastirmaSatiri[] }) {
  return (
    <SimpleGrid cols={{ base: 2, sm: 3, lg: 6 }}>
      {(Object.keys(durumlar) as KarsilastirmaDurumu[]).map((d) => (
        <div key={d}>
          <Text fw={700} size="lg">
            {satirlar.filter((s) => s.status === d).length}
          </Text>
          <Text size="xs" c="dimmed">
            {durumlar[d].etiket}
          </Text>
        </div>
      ))}
    </SimpleGrid>
  )
}

function Satirlar({ satirlar }: { satirlar: KarsilastirmaSatiri[] }) {
  if (!satirlar.length) return <Text c="dimmed">Cetvelde ve modelde karşılaştırılacak kalem yok.</Text>
  return (
    <Table.ScrollContainer minWidth={780}>
      <Table>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Durum</Table.Th>
            <Table.Th>Poz</Table.Th>
            <Table.Th ta="right">Cetvel</Table.Th>
            <Table.Th ta="right">Model</Table.Th>
            <Table.Th ta="right">Fark</Table.Th>
            <Table.Th ta="right">Tutar farkı</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {satirlar.map((s, i) => (
            <Table.Tr key={i}>
              <Table.Td>
                <span className={`hk-tag ${durumlar[s.status].sinif}`}>{durumlar[s.status].etiket}</span>
              </Table.Td>
              <Table.Td>
                <Text size="sm" fw={600}>
                  {s.label}
                </Text>
                <Text size="xs" c="dimmed">
                  {s.name}
                </Text>
                {s.note && <Text size="xs">{s.note}</Text>}
              </Table.Td>
              <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>
                {s.tenderQuantity !== null ? `${formatMiktar(s.tenderQuantity)} ${s.unit}` : '—'}
              </Table.Td>
              <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>
                {s.modelQuantity !== null ? `${formatMiktar(s.modelQuantity)} ${s.unit}` : '—'}
              </Table.Td>
              <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>
                {s.difference !== null ? isaretli(s.difference, formatMiktar) : '—'}
                {s.differencePercent !== null && (
                  <Text size="xs" c="dimmed">
                    {isaretli(s.differencePercent, formatYuzde)}
                  </Text>
                )}
              </Table.Td>
              <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>
                {s.amountDifference !== null ? isaretli(s.amountDifference, formatPara) : '—'}
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
      <Text size="xs" c="dimmed" mt="xs">
        Fark = model − cetvel. Tutar farkı teklifinizin birim fiyatıyla, teklif yoksa birim fiyat listesiyle hesaplanır.
      </Text>
    </Table.ScrollContainer>
  )
}
