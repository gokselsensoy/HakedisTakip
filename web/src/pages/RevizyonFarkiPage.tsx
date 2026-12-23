import { Alert, Button, Center, Group, Loader, Modal, Paper, Select, SimpleGrid, Stack, Table, Text, Title } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { IconCheck, IconCube, IconMessageReport, IconX } from '@tabler/icons-react'
import { lazy, Suspense, useMemo, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { dosyaIndir } from '../api/client'
import { useSozlesmeler } from '../api/hooks'
import { useEslesmeKarari, useFark, useFiyatTarihi, useMetrajOnayla, useModeller } from '../api/takeoff'
import type { FarkElemani, RevizyonFarki } from '../api/types'
import type { Boya, GorunenModel } from '../components/IfcGoruntuleyici'
import { SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { formatMiktar, formatPara, formatYuzde } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { BCF_ACIKLAMASI, degisiklikGorunumu, sinifAdi } from '../lib/takeoff'

const IfcGoruntuleyici = lazy(() => import('../components/IfcGoruntuleyici'))

const isaretli = (n: number, bicim: (n: number) => string) => `${n > 0 ? '+' : ''}${bicim(n)}`
const elemanAdi = (e: FarkElemani) => `${sinifAdi(e.ifcClass)} ${e.name ?? e.globalId}`

export function RevizyonFarkiPage() {
  const { id } = useParams() as { id: string }
  const [parametreler, setParametreler] = useSearchParams()
  const { tarih, setTarih, bekleniyor } = useFiyatTarihi(id)
  const [onayAcik, setOnayAcik] = useState(false)
  const [iniyor, setIniyor] = useState(false)
  const baz = parametreler.get('baz')
  const modeller = useModeller()
  const model = modeller.data?.find((m) => m.revisions.some((r) => r.id === id))
  const sorgu = useFark(id, baz, tarih)
  const onaylayabilir = useYetki('ApproveChanges')
  const f = sorgu.data

  return (
    <>
      <SayfaBasligi
        ust={<Link to="/modeller">Modeller</Link>}
        baslik={f ? `${f.base.label} → ${f.target.label}` : 'Revizyon farkı'}
        aciklama={model?.name}
        sag={
          <>
            <Select
              aria-label="Karşılaştırılan revizyon"
              w={150}
              allowDeselect={false}
              data={model?.revisions.filter((r) => r.id !== id && r.status === 'Ready').map((r) => ({ value: r.id, label: r.label })) ?? []}
              value={baz}
              onChange={(v) => v && setParametreler({ baz: v }, { replace: true })}
            />
            <DateInput aria-label="Birim fiyat tarihi" leftSection={<Text size="xs">Fiyat</Text>} leftSectionWidth={50} w={170} valueFormat="DD.MM.YYYY" value={tarih} onChange={setTarih} />
            <Button
              variant="default"
              leftSection={<IconMessageReport size={16} />}
              disabled={!f}
              loading={iniyor}
              title={BCF_ACIKLAMASI}
              onClick={() => {
                setIniyor(true)
                dosyaIndir(`/takeoff/revisions/${id}/bcf?baseId=${baz}&priceDate=${tarih}`, 'revizyon-farki.bcf').catch(hataBildir).finally(() => setIniyor(false))
              }}
            >
              Tasarımcıya BCF
            </Button>
            {onaylayabilir && f && !f.target.approval && (
              <Button variant="gold" leftSection={<IconCheck size={16} />} onClick={() => setOnayAcik(true)}>
                Metrajı onayla
              </Button>
            )}
          </>
        }
      />
      <SorguDurumu yukleniyor={bekleniyor || sorgu.isLoading} hata={sorgu.error}>
        {f && (
          <Stack>
            {f.target.approval && (
              <Alert color="olive">
                Bu revizyonun metrajı onaylandı. <Link to={`/sozlesmeler/${f.target.approval.contractId}`}>Sözleşmeye git</Link>
              </Alert>
            )}
            <Pozlar fark={f} />
            <Adaylar fark={f} />
            <Degisiklikler fark={f} />
          </Stack>
        )}
      </SorguDurumu>
      {onayAcik && f && model && <OnayModal fark={f} projeId={model.projectId} onKapat={() => setOnayAcik(false)} />}
    </>
  )
}

function Pozlar({ fark: f }: { fark: RevizyonFarki }) {
  const degisen = f.pozs.filter((p) => p.quantityChange !== 0)
  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm" align="flex-end">
        <Title order={4} className="hk-section-title">
          Maliyet etkisi
        </Title>
        <Text fw={700} fz={24} c={f.totalAmountChange > 0 ? 'red' : undefined}>
          {isaretli(f.totalAmountChange, formatPara)}
        </Text>
      </Group>
      {degisen.length ? (
        <Table.ScrollContainer minWidth={600}>
          <Table>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Poz</Table.Th>
                <Table.Th ta="right">{f.base.label}</Table.Th>
                <Table.Th ta="right">{f.target.label}</Table.Th>
                <Table.Th ta="right">Fark</Table.Th>
                <Table.Th ta="right">Birim fiyat</Table.Th>
                <Table.Th ta="right">Tutar farkı</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {degisen.map((p) => (
                <Table.Tr key={p.pozCode}>
                  <Table.Td>
                    <Text fw={600} size="sm">
                      {p.pozCode}
                    </Text>
                    <Text size="xs" c="dimmed">
                      {p.description ?? 'Birim fiyat listesinde yok'}
                    </Text>
                  </Table.Td>
                  <Table.Td ta="right">{formatMiktar(p.baseQuantity)}</Table.Td>
                  <Table.Td ta="right">{formatMiktar(p.targetQuantity)}</Table.Td>
                  <Table.Td ta="right" fw={600} style={{ whiteSpace: 'nowrap' }}>
                    {isaretli(p.quantityChange, formatMiktar)} {p.unit}
                  </Table.Td>
                  <Table.Td ta="right">{p.unitPrice !== null && formatPara(p.unitPrice)}</Table.Td>
                  <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>{p.amountChange !== null && isaretli(p.amountChange, formatPara)}</Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      ) : (
        <Text c="dimmed">Poz miktarlarında fark yok.</Text>
      )}
    </Paper>
  )
}

/** GlobalId'si değişmiş ama aynı görünen elemanlar: kullanıcı onaylayana kadar silinen + eklenen sayılır. */
function Adaylar({ fark: f }: { fark: RevizyonFarki }) {
  const karar = useEslesmeKarari()
  const duzenleyebilir = useYetki('ManageContracts') && !f.target.approval
  const verilen = f.decisions.length
  if (!f.candidates.length && !verilen) return null
  const ver = (baseGlobalId: string, targetGlobalId: string, isSame: boolean | null) =>
    karar.mutate({ baseId: f.base.id, targetId: f.target.id, baseGlobalId, targetGlobalId, isSame })

  return (
    <Paper withBorder p="md">
      <Title order={4} className="hk-section-title" mb={4}>
        Kimliği değişmiş olabilecek elemanlar
      </Title>
      <Text size="sm" c="dimmed" mb="sm">
        Aynı sınıf, kat ve yerde ama GlobalId’si farklı. Aynı elemansa birleştirin; yoksa silinen ve eklenen olarak kalırlar.
        {verilen > 0 && ` Verilen karar: ${verilen}.`}
      </Text>
      {f.candidates.map((a) => (
        <Group key={a.base.globalId + a.target.globalId} justify="space-between" py={6}>
          <Text size="sm">
            <b>{elemanAdi(a.base)}</b> → <b>{elemanAdi(a.target)}</b> · {a.base.storey} · örtüşme {formatYuzde(a.overlap * 100)}
          </Text>
          {duzenleyebilir && (
            <Group gap="xs">
              <Button size="compact-sm" variant="light" leftSection={<IconCheck size={14} />} disabled={karar.isPending} onClick={() => ver(a.base.globalId, a.target.globalId, true)}>
                Aynı eleman
              </Button>
              <Button size="compact-sm" variant="default" leftSection={<IconX size={14} />} disabled={karar.isPending} onClick={() => ver(a.base.globalId, a.target.globalId, false)}>
                Farklı
              </Button>
            </Group>
          )}
        </Group>
      ))}
      {duzenleyebilir && verilen > 0 && (
        <Button size="compact-sm" variant="subtle" loading={karar.isPending} onClick={() => f.decisions.forEach((d) => ver(d.baseGlobalId, d.targetGlobalId, null))}>
          Kararları geri al
        </Button>
      )}
    </Paper>
  )
}

function Degisiklikler({ fark: f }: { fark: RevizyonFarki }) {
  const [acik, setAcik] = useState(false)
  const [secili, setSecili] = useState<string | null>(null)
  const modeller = useMemo<GorunenModel[]>(() => {
    const boyalar: Record<string, Boya> = {}
    const silinen: Record<string, Boya> = {}
    for (const c of f.changes) {
      const { renk, opaklik } = degisiklikGorunumu[c.kind]
      if (c.kind === 'Deleted') silinen[c.base!.globalId] = { renk, opaklik }
      else boyalar[c.target!.globalId] = { renk, opaklik }
    }
    const silinenler = Object.keys(silinen)
    return [
      { revizyonId: f.target.id, boyalar },
      ...(silinenler.length ? [{ revizyonId: f.base.id, yalniz: silinenler, boyalar: silinen }] : []),
    ]
  }, [f])

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <div>
          <Title order={4} className="hk-section-title">
            Değişen elemanlar
          </Title>
          <Group gap="md">
            {Object.entries(degisiklikGorunumu).map(([tur, g]) => (
              <Group gap={6} key={tur}>
                <span style={{ width: 12, height: 12, borderRadius: 3, background: g.renk, opacity: g.opaklik ?? 1 }} />
                <Text size="sm">
                  {g.etiket}: {f.changes.filter((c) => c.kind === tur).length}
                </Text>
              </Group>
            ))}
            <Text size="sm" c="dimmed">
              Aynı: {f.unchangedCount}
            </Text>
          </Group>
        </div>
        <Button variant="light" leftSection={<IconCube size={16} />} onClick={() => setAcik((a) => !a)}>
          {acik ? '3B görünümü kapat' : '3B’de göster'}
        </Button>
      </Group>
      {acik && (
        <Suspense fallback={<Center h={480}><Loader /></Center>}>
          <IfcGoruntuleyici modeller={modeller} secili={secili} onSec={setSecili} yukseklik={480} />
        </Suspense>
      )}
      <Table.ScrollContainer minWidth={600} mt="sm">
        <Table highlightOnHover>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Durum</Table.Th>
              <Table.Th>Eleman</Table.Th>
              <Table.Th>Kat</Table.Th>
              <Table.Th>Farklı olan</Table.Th>
              <Table.Th ta="right">Tutar farkı</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {f.changes.map((c) => {
              const e = (c.target ?? c.base)!
              return (
                <Table.Tr key={c.kind + e.globalId} style={{ cursor: 'pointer' }} bg={secili === e.globalId ? 'var(--hk-gold-tint)' : undefined} onClick={() => setSecili(e.globalId)}>
                  <Table.Td>
                    <Group gap={6} wrap="nowrap">
                      <span style={{ width: 10, height: 10, borderRadius: 3, background: degisiklikGorunumu[c.kind].renk, opacity: degisiklikGorunumu[c.kind].opaklik ?? 1 }} />
                      {degisiklikGorunumu[c.kind].etiket}
                    </Group>
                  </Table.Td>
                  <Table.Td>
                    <Text size="sm" fw={600}>
                      {elemanAdi(e)}
                    </Text>
                    <Text size="xs" c="dimmed">
                      {c.base && c.target && c.base.typeName !== c.target.typeName ? `${c.base.typeName} → ${c.target.typeName}` : e.typeName}
                    </Text>
                  </Table.Td>
                  <Table.Td>{e.storey}</Table.Td>
                  <Table.Td>{c.differences.join(', ')}</Table.Td>
                  <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>{c.amountChange !== 0 && isaretli(c.amountChange, formatPara)}</Table.Td>
                </Table.Tr>
              )
            })}
          </Table.Tbody>
        </Table>
      </Table.ScrollContainer>
      <Text size="xs" c="dimmed">
        Eleman tutarları tek tek yuvarlandığından toplamı poz tablosundan kuruş farkıyla ayrılabilir.
      </Text>
    </Paper>
  )
}

function OnayModal({ fark: f, projeId, onKapat }: { fark: RevizyonFarki; projeId: string; onKapat: () => void }) {
  const sozlesmeler = useSozlesmeler(1, projeId)
  const onayla = useMetrajOnayla(f.target.id)
  const navigate = useNavigate()
  const [sozlesme, setSozlesme] = useState<string | null>(null)
  const aktifler = sozlesmeler.data?.items.filter((s) => s.durum === 'Aktif') ?? []
  return (
    <Modal opened onClose={onKapat} title={`${f.target.label} metrajını onayla`}>
      <Stack>
        <Text size="sm">
          Metraj bu haliyle dondurulur ve seçtiğiniz sözleşmenin hakedişlerinde kullanılabilir. {f.base.label} ile farkı ({isaretli(f.totalAmountChange, formatPara)}) sözleşmede bir iş değişikliği taslağı olur;
          taslağı ayrıca inceleyip onaylarsınız.
        </Text>
        {f.candidates.length > 0 && <Alert color="gold">{f.candidates.length} eleman çifti için “aynı mı” kararı verilmedi; silinen ve eklenen olarak sayılacaklar.</Alert>}
        <Select
          label="Sözleşme"
          placeholder={sozlesmeler.isLoading ? 'Yükleniyor…' : aktifler.length ? 'Seçin' : 'Projede aktif sözleşme yok'}
          data={aktifler.map((s) => ({ value: s.id, label: `${s.sozlesmeNo} — ${s.konu}` }))}
          value={sozlesme}
          onChange={setSozlesme}
        />
        <SimpleGrid cols={2}>
          <Button variant="default" onClick={onKapat}>
            Vazgeç
          </Button>
          <Button
            variant="gold"
            disabled={!sozlesme}
            loading={onayla.isPending}
            onClick={() =>
              onayla.mutate(
                { contractId: sozlesme!, baseRevisionId: f.base.id, priceDate: f.priceDate },
                {
                  onSuccess: () => {
                    basariBildir('Metraj onaylandı. İş değişikliği taslağı birkaç saniye içinde sözleşmede görünür.')
                    navigate(`/sozlesmeler/${sozlesme}`, { state: { beklenenTaslak: `takeoff:${f.target.id}` } })
                  },
                },
              )
            }
          >
            Onayla
          </Button>
        </SimpleGrid>
      </Stack>
    </Modal>
  )
}
