import { Alert, Button, Center, Checkbox, Group, Loader, Pagination, Paper, Progress, Select, SimpleGrid, Stack, Table, Tabs, Text, TextInput } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { IconAlertTriangle, IconDownload, IconMessageReport, IconSearch } from '@tabler/icons-react'
import { lazy, Suspense, useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { dosyaIndir } from '../api/client'
import { useFiyatTarihi, useMetraj } from '../api/takeoff'
import type { ModelElemani, ModelMetraji } from '../api/types'
import type { Boya } from '../components/IfcGoruntuleyici'
import { SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { TipEslemeModal } from '../components/TipEslemeModal'
import { hataBildir } from '../lib/bildirim'
import { formatMiktar, formatPara, formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { BCF_ACIKLAMASI, geometriNotu, katmanEtiketi, kaynakEtiketi, sinifAdi } from '../lib/takeoff'

const IfcGoruntuleyici = lazy(() => import('../components/IfcGoruntuleyici'))

export function ModelMetrajPage() {
  const { id } = useParams() as { id: string }
  const { tarih, setTarih, bekleniyor } = useFiyatTarihi(id)
  const [iniyor, setIniyor] = useState<'excel' | 'bcf' | null>(null)
  const sorgu = useMetraj(id, tarih)
  const m = sorgu.data
  const indir = (tur: 'excel' | 'bcf') => {
    setIniyor(tur)
    dosyaIndir(`/takeoff/revisions/${id}/${tur}?priceDate=${tarih}`, tur === 'bcf' ? 'model.bcf' : 'metraj.xlsx').catch(hataBildir).finally(() => setIniyor(null))
  }

  return (
    <>
      <SayfaBasligi
        ust={<Link to="/modeller">Modeller</Link>}
        baslik={m ? `${m.revision.label} metrajı` : 'Metraj'}
        aciklama={m && `${m.revision.fileName} · ${m.elements.length} eleman`}
        sag={
          <>
            <DateInput aria-label="Birim fiyat tarihi" leftSection={<Text size="xs">Fiyat</Text>} leftSectionWidth={50} w={170} valueFormat="DD.MM.YYYY" value={tarih} onChange={setTarih} />
            <Button variant="default" leftSection={<IconMessageReport size={16} />} disabled={!m} loading={iniyor === 'bcf'} title={BCF_ACIKLAMASI} onClick={() => indir('bcf')}>
              Tasarımcıya BCF
            </Button>
            <Button variant="gold" leftSection={<IconDownload size={16} />} disabled={!m} loading={iniyor === 'excel'} onClick={() => indir('excel')}>
              Metraj cetveli
            </Button>
          </>
        }
      />
      <SorguDurumu yukleniyor={bekleniyor || sorgu.isLoading} hata={sorgu.error}>{m && <Icerik metraj={m} tarih={tarih} />}</SorguDurumu>
    </>
  )
}

function Icerik({ metraj: m, tarih }: { metraj: ModelMetraji; tarih: string | null }) {
  const [sekme, setSekme] = useState<string | null>('pozlar')
  const [secili, setSecili] = useState<string | null>(null)
  const [eslenen, setEslenen] = useState<ModelElemani | null>(null)
  const eslenmeyen = m.unmapped.reduce((t, u) => t + u.count, 0)
  const sorunlu = m.elements.filter((e) => e.issues.length).length
  const not = geometriNotu[m.revision.geometryStatus]
  // 3B'de eşlenmeyenler kırmızı, uyarısı olanlar turuncu görünür.
  const modeller = useMemo(() => {
    const boyalar: Record<string, Boya> = {}
    for (const e of m.elements)
      if (e.layer === 'None') boyalar[e.globalId] = { renk: '#c0392b' }
      else if (e.issues.length) boyalar[e.globalId] = { renk: '#e07b00' }
    return [{ revizyonId: m.revision.id, boyalar }]
  }, [m])
  const eslemeAc = (ifcClass: string, typeName: string) =>
    setEslenen(m.elements.find((e) => e.ifcClass === ifcClass && e.typeName === typeName) ?? null)

  return (
    <Stack>
      <SimpleGrid cols={{ base: 1, xs: 2, lg: 4 }}>
        <Kart baslik="Toplam tutar" deger={formatPara(m.totalAmount)} alt={`${formatTarih(m.priceDate)} fiyatlarıyla`} />
        <Kart baslik="Poza bağlı eleman" deger={`${m.elements.length - eslenmeyen} / ${m.elements.length}`} alt={eslenmeyen ? `${eslenmeyen} eleman metrajda yok` : 'Eksik kalem yok'} uyari={eslenmeyen > 0} />
        <Kart baslik="Uyarılı eleman" deger={String(sorunlu)} alt={sorunlu ? 'Elemanlar sekmesinde süzün' : 'Miktar ve geometri uyumlu'} uyari={sorunlu > 0} />
        <Kart baslik="Metraj hazırlığı" deger={m.revision.readiness?.score != null ? `${m.revision.readiness.score} / 100` : '—'} alt="IDS kurallarına göre" />
      </SimpleGrid>
      {not && (
        <Alert color="gold" icon={<IconAlertTriangle size={18} />}>
          {not}
        </Alert>
      )}
      {!m.measurementRules.isVerified && (
        <Text size="sm" c="dimmed">
          Ölçü kuralları doğrulanmamış: boşluk düşme, kalıp teması ve donatı oranı varsayılan değerlerle hesaplandı. <Link to="/esleme?sekme=olcu">Kuralları gör</Link>
        </Text>
      )}
      <Paper withBorder p="md">
        <Tabs value={sekme} onChange={setSekme} keepMounted={false}>
          <Tabs.List mb="md">
            <Tabs.Tab value="pozlar">Pozlar</Tabs.Tab>
            <Tabs.Tab value="elemanlar">Elemanlar</Tabs.Tab>
            <Tabs.Tab value="eksikler">Eksik kalemler{m.unmapped.length > 0 && ` (${m.unmapped.length})`}</Tabs.Tab>
            <Tabs.Tab value="3b">3B görünüm</Tabs.Tab>
            <Tabs.Tab value="hazirlik">Hazırlık</Tabs.Tab>
          </Tabs.List>
          <Tabs.Panel value="pozlar">
            <Pozlar metraj={m} />
          </Tabs.Panel>
          <Tabs.Panel value="elemanlar">
            <Elemanlar elemanlar={m.elements} onSec={(e) => { setSecili(e.globalId); setSekme('3b') }} />
          </Tabs.Panel>
          <Tabs.Panel value="eksikler">
            <Eksikler metraj={m} onEsle={eslemeAc} />
          </Tabs.Panel>
          <Tabs.Panel value="3b">
            <SimpleGrid cols={{ base: 1, lg: 2 }}>
              <Suspense fallback={<Center h={520}><Loader /></Center>}>
                <IfcGoruntuleyici modeller={modeller} secili={secili} onSec={setSecili} />
              </Suspense>
              <SeciliEleman eleman={m.elements.find((e) => e.globalId === secili)} onEsle={(e) => eslemeAc(e.ifcClass, e.typeName)} />
            </SimpleGrid>
          </Tabs.Panel>
          <Tabs.Panel value="hazirlik">
            <Hazirlik metraj={m} />
          </Tabs.Panel>
        </Tabs>
      </Paper>
      {eslenen && (
        <TipEslemeModal ifcClass={eslenen.ifcClass} typeName={eslenen.typeName} mevcut={eslenen.lines} haric={eslenen.layer === 'Excluded'} tarih={tarih} onKapat={() => setEslenen(null)} />
      )}
    </Stack>
  )
}

function Kart({ baslik, deger, alt, uyari }: { baslik: string; deger: string; alt: string; uyari?: boolean }) {
  return (
    <Paper withBorder p="md">
      <Text size="sm" c="dimmed">
        {baslik}
      </Text>
      <Text fw={700} fz={22}>
        {deger}
      </Text>
      <Text size="xs" c={uyari ? 'red' : 'dimmed'}>
        {alt}
      </Text>
    </Paper>
  )
}

function Pozlar({ metraj: m }: { metraj: ModelMetraji }) {
  if (!m.totals.length)
    return (
      <Alert color="gold">
        Hiçbir eleman poza bağlanmadı. <Link to="/esleme">Eşleme kurallarından</Link> başlangıç kurallarını ekleyin veya “Eksik kalemler” sekmesinden tipleri tek tek bağlayın.
      </Alert>
    )
  return (
    <Table.ScrollContainer minWidth={600}>
      <Table>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Poz no</Table.Th>
            <Table.Th>Tanım</Table.Th>
            <Table.Th ta="right">Miktar</Table.Th>
            <Table.Th ta="right">Birim fiyat</Table.Th>
            <Table.Th ta="right">Tutar</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {m.totals.map((t) => (
            <Table.Tr key={t.pozCode}>
              <Table.Td fw={600} style={{ whiteSpace: 'nowrap' }}>
                {t.pozCode}
              </Table.Td>
              <Table.Td>{t.description ?? <Text c="red" size="sm">Bu tarihte geçerli birim fiyat listesinde yok</Text>}</Table.Td>
              <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>
                {formatMiktar(t.quantity)} {t.unit}
              </Table.Td>
              <Table.Td ta="right">{t.unitPrice !== null && formatPara(t.unitPrice)}</Table.Td>
              <Table.Td ta="right">{t.amount !== null && formatPara(t.amount)}</Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
        <Table.Tfoot>
          <Table.Tr>
            <Table.Th colSpan={4} ta="right">
              Toplam
            </Table.Th>
            <Table.Th ta="right">{formatPara(m.totalAmount)}</Table.Th>
          </Table.Tr>
        </Table.Tfoot>
      </Table>
    </Table.ScrollContainer>
  )
}

const SAYFA_BOYU = 50

function Elemanlar({ elemanlar, onSec }: { elemanlar: ModelElemani[]; onSec: (e: ModelElemani) => void }) {
  const [arama, setArama] = useState('')
  const [kat, setKat] = useState<string | null>(null)
  const [sinif, setSinif] = useState<string | null>(null)
  const [sorunlu, setSorunlu] = useState(false)
  const [sayfa, setSayfa] = useState(1)
  const katlar = useMemo(() => [...new Set(elemanlar.map((e) => e.storey).filter((k) => k !== null))], [elemanlar])
  const siniflar = useMemo(() => [...new Set(elemanlar.map((e) => e.ifcClass))], [elemanlar])
  const aranan = arama.trim().toLocaleLowerCase('tr')
  const satirlar = elemanlar.filter(
    (e) =>
      (!kat || e.storey === kat) &&
      (!sinif || e.ifcClass === sinif) &&
      (!sorunlu || e.issues.length > 0 || e.layer === 'None') &&
      (!aranan || `${e.name} ${e.typeName} ${e.globalId}`.toLocaleLowerCase('tr').includes(aranan)),
  )
  const suz = <T,>(ayarla: (v: T) => void) => (v: T) => {
    ayarla(v)
    setSayfa(1)
  }
  return (
    <Stack>
      <Group align="center">
        <TextInput aria-label="Eleman ara" placeholder="Ad, tip veya GlobalId" leftSection={<IconSearch size={16} />} value={arama} onChange={(e) => suz(setArama)(e.currentTarget.value)} />
        <Select aria-label="Kat" placeholder="Tüm katlar" clearable w={160} data={katlar} value={kat} onChange={suz(setKat)} />
        <Select aria-label="Sınıf" placeholder="Tüm sınıflar" clearable w={160} data={siniflar.map((s) => ({ value: s, label: sinifAdi(s) }))} value={sinif} onChange={suz(setSinif)} />
        <Checkbox label="Yalnız eksik veya uyarılı" checked={sorunlu} onChange={(e) => suz(setSorunlu)(e.currentTarget.checked)} />
      </Group>
      <Table.ScrollContainer minWidth={820}>
        <Table highlightOnHover>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Eleman</Table.Th>
              <Table.Th>Kat</Table.Th>
              <Table.Th>Eşleme</Table.Th>
              <Table.Th>Pozlar</Table.Th>
              <Table.Th />
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {satirlar.slice((sayfa - 1) * SAYFA_BOYU, sayfa * SAYFA_BOYU).map((e) => (
              <Table.Tr key={e.globalId}>
                <Table.Td>
                  <Text fw={600} size="sm">
                    {sinifAdi(e.ifcClass)} {e.name}
                  </Text>
                  <Text size="xs" c="dimmed">
                    {e.typeName}
                  </Text>
                </Table.Td>
                <Table.Td>{e.storey}</Table.Td>
                <Table.Td>
                  <Text size="sm" c={e.layer === 'None' ? 'red' : undefined}>
                    {katmanEtiketi[e.layer]}
                  </Text>
                </Table.Td>
                <Table.Td>
                  {e.lines.map((l) => (
                    <Text size="sm" key={l.pozCode + l.basis}>
                      {l.pozCode}: {formatMiktar(l.quantity)} {l.unit}
                    </Text>
                  ))}
                  {e.issues.map((i) => (
                    <Text size="xs" c="red" key={i.message}>
                      {i.message}
                    </Text>
                  ))}
                </Table.Td>
                <Table.Td ta="right">
                  <Button size="compact-sm" variant="light" onClick={() => onSec(e)}>
                    3B’de göster
                  </Button>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Table.ScrollContainer>
      <Group justify="space-between">
        <Text size="sm" c="dimmed">
          {satirlar.length} eleman
        </Text>
        {satirlar.length > SAYFA_BOYU && <Pagination total={Math.ceil(satirlar.length / SAYFA_BOYU)} value={sayfa} onChange={setSayfa} />}
      </Group>
    </Stack>
  )
}

function Eksikler({ metraj: m, onEsle }: { metraj: ModelMetraji; onEsle: (ifcClass: string, typeName: string) => void }) {
  const duzenleyebilir = useYetki('ManageContracts')
  if (!m.unmapped.length) return <Text c="dimmed">Bütün elemanlar bir poza bağlı veya metraj dışı işaretli.</Text>
  return (
    <Stack>
      <Text size="sm" c="dimmed">
        Aşağıdaki tiplerin hiçbir pozu yok; metrajda eksik kalem olabilirler. Poz bağlayın veya “metraja girmez” olarak işaretleyin.
      </Text>
      <Table>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Sınıf</Table.Th>
            <Table.Th>Tip</Table.Th>
            <Table.Th ta="right">Eleman</Table.Th>
            {duzenleyebilir && <Table.Th />}
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {m.unmapped.map((u) => (
            <Table.Tr key={u.ifcClass + u.typeName}>
              <Table.Td fw={600}>{sinifAdi(u.ifcClass)}</Table.Td>
              <Table.Td>{u.typeName || 'Tipsiz'}</Table.Td>
              <Table.Td ta="right">{u.count}</Table.Td>
              {duzenleyebilir && (
                <Table.Td ta="right">
                  <Button size="compact-sm" variant="light" onClick={() => onEsle(u.ifcClass, u.typeName)}>
                    Poz bağla
                  </Button>
                </Table.Td>
              )}
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </Stack>
  )
}

function SeciliEleman({ eleman: e, onEsle }: { eleman: ModelElemani | undefined; onEsle: (e: ModelElemani) => void }) {
  const duzenleyebilir = useYetki('ManageContracts')
  if (!e)
    return (
      <Text c="dimmed" size="sm">
        Pozunu ve miktarını görmek için modelde bir elemana tıklayın. Kırmızı elemanlar hiçbir poza bağlı değil, turuncu olanlarda uyarı var.
      </Text>
    )
  return (
    <Stack gap="sm">
      <div>
        <Text fw={700} fz={18}>
          {sinifAdi(e.ifcClass)} {e.name}
        </Text>
        <Text size="sm" c="dimmed">
          {[e.typeName, e.storey, e.materials, e.concreteClass !== e.materials && e.concreteClass].filter(Boolean).join(' · ')}
        </Text>
        <Text size="xs" c="dimmed" ff="monospace">
          {e.globalId}
        </Text>
      </div>
      {e.lines.length > 0 && (
        <Table>
          <Table.Tbody>
            {e.lines.map((l) => (
              <Table.Tr key={l.pozCode + l.basis}>
                <Table.Td fw={600}>{l.pozCode}</Table.Td>
                <Table.Td ta="right">
                  {formatMiktar(l.quantity)} {l.unit}
                </Table.Td>
                <Table.Td>
                  <Text size="xs" c="dimmed">
                    {kaynakEtiketi[l.source]}
                  </Text>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      )}
      <Text size="sm">Eşleme: {katmanEtiketi[e.layer]}</Text>
      {e.issues.map((i) => (
        <Alert key={i.message} color="gold" p="xs">
          {i.message}
        </Alert>
      ))}
      {duzenleyebilir && (
        <Group>
          <Button variant="light" onClick={() => onEsle(e)}>
            Bu tipin pozlarını değiştir
          </Button>
        </Group>
      )}
    </Stack>
  )
}

function Hazirlik({ metraj: m }: { metraj: ModelMetraji }) {
  const r = m.revision.readiness
  if (!r) return <Text c="dimmed">Hazırlık denetimi geometri servisiyle yapılır; bu revizyon için sonuç yok.</Text>
  const adlar = new Map(m.elements.map((e) => [e.globalId, `${sinifAdi(e.ifcClass)} ${e.name ?? e.globalId}`]))
  return (
    <Stack>
      <Text size="sm" c="dimmed">
        Modelin metraja uygunluğu buildingSMART IDS kurallarıyla ölçülür. Skor, uygulanabilen kuralların ortalama geçme oranıdır.
      </Text>
      {r.checks
        .filter((k) => k.applicable > 0)
        .map((k) => (
          <div key={k.name}>
            <Group justify="space-between" mb={4}>
              <Text size="sm" fw={600}>
                {k.name.replace(/^Hacim: IFC(.+)$/, (_, s: string) => `Hacim: ${sinifAdi(`Ifc${s[0]}${s.slice(1).toLowerCase()}`)}`)}
              </Text>
              <Text size="sm">
                {k.passed} / {k.applicable}
              </Text>
            </Group>
            <Progress value={(k.passed / k.applicable) * 100} color={k.passed === k.applicable ? 'olive' : 'gold'} aria-label={k.name} />
            <Text size="xs" c="dimmed" mt={4}>
              {k.description}
              {k.failed.length > 0 && `. Sağlamayanlar: ${k.failed.slice(0, 8).map((g) => adlar.get(g) ?? g).join(', ')}${k.failed.length > 8 ? '…' : ''}`}
            </Text>
          </div>
        ))}
    </Stack>
  )
}
