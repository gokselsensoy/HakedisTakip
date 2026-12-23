import { ActionIcon, Alert, Anchor, Button, FileButton, Group, Modal, NumberInput, Pagination, Paper, SegmentedControl, Select, SimpleGrid, Stack, Table, Tabs, Text, TextInput, Title } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { modals } from '@mantine/modals'
import { IconDownload, IconFileInvoice, IconPlus, IconTrash, IconUpload } from '@tabler/icons-react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { dosyaIndir } from '../api/client'
import { useSozlesmeler } from '../api/hooks'
import { belgeAdresi, useIhaleBelgesiSil, useIhaleBelgesiYukle, useIhaleGuncelle, useIhaleler, useIhaleRaporu, useIhaleSil, useSozlesmeyeAktar } from '../api/ihale'
import type { Bulgu, BulguOnemi, FiyatDisiUnsur, Ihale, IhaleBelgesi, IhaleRaporu, SartnameAlani } from '../api/types'
import { ModelKarsilastirma } from '../components/ModelKarsilastirma'
import { OzetKarti, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { formatBoyut, formatMiktar, formatPara, formatTarih, formatYuzde } from '../lib/format'
import { useYetki } from '../lib/oturum'

const onemEtiketi: Record<BulguOnemi, string> = { Error: 'Hata', Warning: 'Uyarı', Info: 'Bilgi' }
const onemSinifi: Record<BulguOnemi, string> = { Error: 'hata', Warning: 'bekliyor', Info: 'taslak' }
const turEtiketi: Record<Bulgu['category'], string> = { Schedule: 'Cetvel', Catalog: 'Birim fiyat', Tariff: 'Tarif', Clause: 'Şartname', Offer: 'Teklif' }

export function IhaleDetayPage() {
  const { id } = useParams() as { id: string }
  const ihaleler = useIhaleler()
  const rapor = useIhaleRaporu(id)
  const ihale = ihaleler.data?.find((i) => i.id === id)
  const duzenleyebilir = useYetki('ManageContracts') && !ihale?.contractId
  const [iniyor, setIniyor] = useState(false)
  const [aktarAcik, setAktarAcik] = useState(false)
  const teklifHatasi = rapor.data?.findings.some((b) => b.category === 'Offer' && b.severity === 'Error')

  return (
    <>
      <SayfaBasligi
        ust={<Link to="/ihaleler">İhaleler</Link>}
        baslik={ihale?.name ?? 'İhale'}
        aciklama={ihale && `${ihale.projectName}${ihale.registrationNo ? ` · İKN ${ihale.registrationNo}` : ''} · ${formatTarih(ihale.priceDate)} fiyatlarıyla`}
        sag={
          <>
            <Button
              variant="default"
              leftSection={<IconDownload size={16} />}
              loading={iniyor}
              disabled={!ihale?.documents.length}
              onClick={() => {
                setIniyor(true)
                dosyaIndir(`/tenders/${id}/excel`, 'ihale-kontrol.xlsx').catch(hataBildir).finally(() => setIniyor(false))
              }}
            >
              Excel raporu
            </Button>
            {duzenleyebilir && rapor.data?.offer && (
              <Button variant="gold" leftSection={<IconFileInvoice size={16} />} disabled={teklifHatasi} title={teklifHatasi ? 'Önce teklifteki hataları düzeltin' : undefined} onClick={() => setAktarAcik(true)}>
                Sözleşmeye aktar
              </Button>
            )}
          </>
        }
      />
      <SorguDurumu yukleniyor={ihaleler.isLoading || rapor.isLoading} hata={ihaleler.error ?? rapor.error}>
        {ihale && rapor.data ? <Icerik ihale={ihale} rapor={rapor.data} duzenleyebilir={duzenleyebilir} /> : <Text c="dimmed">İhale bulunamadı.</Text>}
      </SorguDurumu>
      {aktarAcik && ihale && <AktarModal ihale={ihale} onKapat={() => setAktarAcik(false)} />}
    </>
  )
}

function Icerik({ ihale, rapor, duzenleyebilir }: { ihale: Ihale; rapor: IhaleRaporu; duzenleyebilir: boolean }) {
  const say = (onem: BulguOnemi) => rapor.findings.filter((b) => b.severity === onem).length
  const bulunan = rapor.fields.filter((a) => a.field.status !== 'NotFound').length
  return (
    <Stack>
      {ihale.contractId && (
        <Alert color="olive">
          Teklif {formatTarih(ihale.sentToContractAt)} tarihinde <Link to={`/sozlesmeler/${ihale.contractId}`}>sözleşmeye</Link> aktarıldı; belgeler artık değiştirilemez.
        </Alert>
      )}
      <SimpleGrid cols={{ base: 1, xs: 2, xl: 4 }}>
        <OzetKarti etiket="Hata" deger={say('Error')} alt={`${say('Warning')} uyarı, ${say('Info')} bilgi`} />
        <OzetKarti etiket="Cetvel kalemi" deger={rapor.items.length} alt={rapor.tariffsFound ? `${rapor.items.filter((k) => k.hasTariff).length} kalemin tarifi bulundu` : 'Tarif metni yüklenmedi'} />
        <OzetKarti etiket="Şartname bilgisi" deger={bulunan} alt="Alıntısıyla birlikte" />
        <OzetKarti etiket="Teklif toplamı" deger={rapor.offer ? formatPara(rapor.offer.calculatedTotal) : '—'} alt={rapor.offer ? 'KDV hariç, yeniden hesaplanan' : 'Teklif yüklenmedi'} />
      </SimpleGrid>
      <Belgeler ihale={ihale} duzenleyebilir={duzenleyebilir} />
      <Paper withBorder p="md">
        <Tabs defaultValue="bulgular" keepMounted={false}>
          <Tabs.List mb="md">
            <Tabs.Tab value="bulgular">Bulgular ({rapor.findings.length})</Tabs.Tab>
            <Tabs.Tab value="sartname">Şartname bilgileri</Tabs.Tab>
            <Tabs.Tab value="cetvel">Cetvel ve teklif</Tabs.Tab>
            <Tabs.Tab value="model">Model karşılaştırması</Tabs.Tab>
            <Tabs.Tab value="ayarlar">Fiyat dışı unsurlar</Tabs.Tab>
          </Tabs.List>
          <Tabs.Panel value="bulgular">
            <Bulgular bulgular={rapor.findings} belgeler={ihale.documents} />
          </Tabs.Panel>
          <Tabs.Panel value="sartname">
            <Sartname alanlar={rapor.fields} />
          </Tabs.Panel>
          <Tabs.Panel value="cetvel">
            <Cetvel rapor={rapor} />
          </Tabs.Panel>
          <Tabs.Panel value="model">
            <ModelKarsilastirma ihale={ihale} />
          </Tabs.Panel>
          <Tabs.Panel value="ayarlar">
            <Ayarlar ihale={ihale} rapor={rapor} duzenleyebilir={duzenleyebilir} />
          </Tabs.Panel>
        </Tabs>
      </Paper>
      <Text size="sm" c="dimmed">
        Bu kontrol karar destek içindir, belgenin tamamını okumanın yerini tutmaz. Her bulguyu yanındaki alıntı ve sayfa ile karşılaştırın.
      </Text>
    </Stack>
  )
}

const silIste = (baslik: string, sil: () => void) =>
  modals.openConfirmModal({
    title: baslik,
    children: <Text size="sm">Dosya kalıcı olarak silinir. Geri alınamaz.</Text>,
    labels: { confirm: 'Sil', cancel: 'Vazgeç' },
    confirmProps: { color: 'red' },
    onConfirm: sil,
  })

function Belgeler({ ihale, duzenleyebilir }: { ihale: Ihale; duzenleyebilir: boolean }) {
  const yukle = useIhaleBelgesiYukle(ihale.id)
  const sil = useIhaleBelgesiSil()
  const ihaleSil = useIhaleSil()
  const navigate = useNavigate()
  const teklifVar = ihale.documents.some((d) => d.isOffer)
  const gonder = (teklif: boolean) => (dosya: File | null) =>
    dosya && yukle.mutate({ teklif, dosya }, { onSuccess: () => basariBildir('Belge okundu; bulgular güncellendi.') })
  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <Title order={4} className="hk-section-title">
          Belgeler
        </Title>
        {duzenleyebilir && (
          <Group gap="xs">
            <FileButton onChange={gonder(false)} accept=".pdf,.xlsx,.csv">
              {(p) => (
                <Button {...p} variant="light" leftSection={<IconUpload size={16} />} loading={yukle.isPending && !yukle.variables.teklif}>
                  İdare belgesi yükle
                </Button>
              )}
            </FileButton>
            <FileButton onChange={gonder(true)} accept=".xlsx,.csv,.pdf">
              {(p) => (
                <Button {...p} variant="light" leftSection={<IconUpload size={16} />} loading={yukle.isPending && yukle.variables.teklif}>
                  {teklifVar ? 'Teklifi değiştir' : 'Fiyatlı teklif yükle'}
                </Button>
              )}
            </FileButton>
            <ActionIcon color="red" variant="subtle" size="lg" aria-label="İhaleyi sil" onClick={() => silIste('İhale ve belgeleri silinsin mi?', () => ihaleSil.mutate(ihale.id, { onSuccess: () => navigate('/ihaleler') }))}>
              <IconTrash size={18} />
            </ActionIcon>
          </Group>
        )}
      </Group>
      {ihale.documents.length ? (
        <Stack gap={6}>
          {ihale.documents.map((d) => (
            <Group key={d.id} justify="space-between" wrap="nowrap">
              <div>
                <Anchor href={belgeAdresi(d.id)} target="_blank" rel="noreferrer" size="sm" fw={600}>
                  {d.fileName}
                </Anchor>
                <Text size="xs" c="dimmed">
                  {d.isOffer ? 'Firmanın teklifi' : 'İdare belgesi'} · {formatBoyut(d.size)} · {pdfMi(d.fileName) ? `${d.pageCount} sayfa · ` : ''}
                  {d.itemCount ? `${d.itemCount} cetvel kalemi` : 'cetvel yok'}
                </Text>
              </div>
              {duzenleyebilir && (
                <ActionIcon color="red" variant="subtle" aria-label={`${d.fileName} sil`} loading={sil.isPending && sil.variables === d.id} onClick={() => silIste(`${d.fileName} silinsin mi?`, () => sil.mutate(d.id))}>
                  <IconTrash size={16} />
                </ActionIcon>
              )}
            </Group>
          ))}
        </Stack>
      ) : (
        <Text size="sm" c="dimmed">
          Birim fiyat teklif cetvelini (PDF veya Excel), idari şartnameyi, sözleşme tasarısını ve varsa birim fiyat tariflerini yükleyin. Belgeler yalnız bu sunucuda işlenir, dışarıya gönderilmez.
        </Text>
      )}
    </Paper>
  )
}

const pdfMi = (ad: string) => ad.toLowerCase().endsWith('.pdf')

/** Alıntı ve kaynağı; PDF ise ilgili sayfa yeni sekmede açılır. */
function Kaynak({ belgeId, belge, sayfa, alinti }: { belgeId: string; belge: string; sayfa: number; alinti: string }) {
  return (
    <Text size="xs" c="dimmed" style={{ overflowWrap: 'anywhere' }}>
      “{alinti}”{' '}
      {pdfMi(belge) ? (
        <Anchor href={belgeAdresi(belgeId, sayfa)} target="_blank" rel="noreferrer" size="xs">
          {belge}, s. {sayfa}
        </Anchor>
      ) : (
        `${belge}, satır ${sayfa}`
      )}
    </Text>
  )
}

function Bulgular({ bulgular, belgeler }: { bulgular: Bulgu[]; belgeler: IhaleBelgesi[] }) {
  const [onem, setOnem] = useState('hepsi')
  const [tur, setTur] = useState<string | null>(null)
  if (!belgeler.length) return <Text c="dimmed">Kontrol, ilk belge yüklenince başlar.</Text>
  if (!bulgular.length) return <Text c="dimmed">Yapılan kontrollerde uyumsuzluk bulunmadı.</Text>
  const turler = [...new Set(bulgular.map((b) => b.category))]
  const gorunen = bulgular.filter((b) => (onem === 'hepsi' || b.severity === onem) && (!tur || b.category === tur))
  return (
    <Stack>
      <Group>
        <SegmentedControl value={onem} onChange={setOnem} data={[{ value: 'hepsi', label: 'Hepsi' }, ...(['Error', 'Warning', 'Info'] as const).map((o) => ({ value: o, label: onemEtiketi[o] }))]} />
        <Select aria-label="Konu" placeholder="Tüm konular" clearable w={170} data={turler.map((t) => ({ value: t, label: turEtiketi[t] }))} value={tur} onChange={setTur} />
      </Group>
      {gorunen.map((b, i) => (
        <Paper key={`${b.rule}-${i}`} withBorder p="sm">
          <Group gap="xs" mb={4}>
            <span className={`hk-tag ${onemSinifi[b.severity]}`}>{onemEtiketi[b.severity]}</span>
            <Text fw={600}>{b.title}</Text>
            <Text size="xs" c="dimmed">
              {turEtiketi[b.category]} · {b.rule}
            </Text>
          </Group>
          <Text size="sm">{b.detail}</Text>
          {b.sources.map((k, j) => (
            <Kaynak key={j} belgeId={k.documentId} belge={k.document} sayfa={k.page} alinti={k.quote} />
          ))}
        </Paper>
      ))}
      {!gorunen.length && <Text c="dimmed">Bu süzgeçte bulgu yok.</Text>}
    </Stack>
  )
}

function Sartname({ alanlar }: { alanlar: SartnameAlani[] }) {
  if (!alanlar.length) return <Text c="dimmed">İdari şartnameyi veya sözleşme tasarısını yükleyin.</Text>
  // Bulunamayanlar sonda, bir arada durur.
  const sirali = [...alanlar.filter((a) => a.field.status !== 'NotFound'), ...alanlar.filter((a) => a.field.status === 'NotFound')]
  const parca = { Specification: 'Şartname', Contract: 'Sözleşme', Other: '' }
  return (
    <Table.ScrollContainer minWidth={720}>
      <Table>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Bilgi</Table.Th>
            <Table.Th>Değer</Table.Th>
            <Table.Th>Belgede geçen metin</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {sirali.map(({ documentId, document, field: f }, i) => (
            <Table.Tr key={i}>
              <Table.Td fw={600}>{f.label}</Table.Td>
              <Table.Td>
                {f.status === 'Found' ? f.value : <Text size="sm" c={f.status === 'Blank' ? 'red' : 'dimmed'}>{f.status === 'Blank' ? 'Boş bırakılmış' : 'Bulunamadı'}</Text>}
                {f.status !== 'NotFound' && (
                  <Text size="xs" c="dimmed">
                    {parca[f.part]} {f.clause && `md. ${f.clause}`}
                  </Text>
                )}
              </Table.Td>
              <Table.Td>{f.quote && f.page && <Kaynak belgeId={documentId} belge={document} sayfa={f.page} alinti={f.quote} />}</Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </Table.ScrollContainer>
  )
}

const SAYFA_BOYU = 50

function Cetvel({ rapor }: { rapor: IhaleRaporu }) {
  const [sayfa, setSayfa] = useState(1)
  if (!rapor.items.length) return <Text c="dimmed">Yüklenen belgelerde birim fiyat teklif cetveli bulunamadı.</Text>
  const teklif = rapor.offer !== null
  return (
    <Stack>
      <Table.ScrollContainer minWidth={760}>
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Poz / sıra</Table.Th>
              <Table.Th>İşin adı</Table.Th>
              <Table.Th ta="right">Miktar</Table.Th>
              {rapor.tariffsFound && <Table.Th>Tarif</Table.Th>}
              {teklif && <Table.Th ta="right">Teklif fiyatı</Table.Th>}
              {teklif && <Table.Th ta="right">Tutar</Table.Th>}
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {rapor.items.slice((sayfa - 1) * SAYFA_BOYU, sayfa * SAYFA_BOYU).map((k, i) => (
              <Table.Tr key={i}>
                <Table.Td fw={600} style={{ whiteSpace: 'nowrap' }}>
                  {k.item.label}
                </Table.Td>
                <Table.Td>
                  {k.item.name}
                  <Text size="xs" c="dimmed">
                    {k.item.section && `${k.item.section} · `}s. {k.item.page}
                  </Text>
                </Table.Td>
                <Table.Td ta="right" style={{ whiteSpace: 'nowrap' }}>
                  {k.item.quantity !== null ? formatMiktar(k.item.quantity) : k.item.rawQuantity || '—'} {k.item.unit}
                </Table.Td>
                {rapor.tariffsFound && <Table.Td>{k.hasTariff ? 'Var' : <Text size="sm" c="red">Yok</Text>}</Table.Td>}
                {teklif && <Table.Td ta="right">{k.offerUnitPrice !== null ? formatPara(k.offerUnitPrice) : '—'}</Table.Td>}
                {teklif && <Table.Td ta="right">{k.offerAmount !== null ? formatPara(k.offerAmount) : '—'}</Table.Td>}
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Table.ScrollContainer>
      {rapor.items.length > SAYFA_BOYU && <Pagination total={Math.ceil(rapor.items.length / SAYFA_BOYU)} value={sayfa} onChange={setSayfa} />}
    </Stack>
  )
}

function Ayarlar({ ihale, rapor, duzenleyebilir }: { ihale: Ihale; rapor: IhaleRaporu; duzenleyebilir: boolean }) {
  const kaydet = useIhaleGuncelle(ihale.id)
  const [tarih, setTarih] = useState<string | null>(ihale.priceDate)
  const [unsurlar, setUnsurlar] = useState<FiyatDisiUnsur[]>(ihale.bands)
  const degistir = (i: number, yeni: Partial<FiyatDisiUnsur>) => setUnsurlar(unsurlar.map((u, j) => (j === i ? { ...u, ...yeni } : u)))
  const gecerli = tarih && unsurlar.every((u) => u.item.trim() && u.minPercent <= u.maxPercent)
  return (
    <Stack>
      <Text size="sm" c="dimmed">
        Şartnamede kalemlerin teklif içindeki oranına puan veriliyorsa aralıkları buraya girin. Teklifin her kalemi aralığıyla karşılaştırılır.
      </Text>
      <DateInput label="Birim fiyat tarihi" w={200} valueFormat="DD.MM.YYYY" value={tarih} onChange={setTarih} disabled={!duzenleyebilir} />
      <Table.ScrollContainer minWidth={640}>
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Poz veya sıra no</Table.Th>
              <Table.Th>Asgari %</Table.Th>
              <Table.Th>Azami %</Table.Th>
              <Table.Th>Puan</Table.Th>
              <Table.Th>Teklifteki oran</Table.Th>
              <Table.Th />
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {unsurlar.map((u, i) => {
              const sonuc = rapor.offer?.bands.find((b) => b.band.item === u.item)
              return (
                <Table.Tr key={i}>
                  <Table.Td>
                    <TextInput aria-label="Poz veya sıra no" miw={130} maxLength={50} value={u.item} disabled={!duzenleyebilir} onChange={(e) => degistir(i, { item: e.currentTarget.value })} />
                  </Table.Td>
                  {(['minPercent', 'maxPercent', 'points'] as const).map((alan) => (
                    <Table.Td key={alan}>
                      <NumberInput
                        aria-label={{ minPercent: 'Asgari oran', maxPercent: 'Azami oran', points: 'Puan' }[alan]}
                        w={100}
                        min={0}
                        max={100}
                        decimalScale={3}
                        decimalSeparator=","
                        value={u[alan]}
                        disabled={!duzenleyebilir}
                        onChange={(v) => degistir(i, { [alan]: Number(v) || 0 })}
                      />
                    </Table.Td>
                  ))}
                  <Table.Td>
                    {sonuc?.percent != null ? <Text size="sm" c={sonuc.inBand ? undefined : 'red'}>{formatYuzde(sonuc.percent)} {sonuc.inBand ? '(aralıkta)' : '(aralık dışında)'}</Text> : '—'}
                  </Table.Td>
                  <Table.Td>
                    {duzenleyebilir && (
                      <ActionIcon color="red" variant="subtle" aria-label="Satırı sil" onClick={() => setUnsurlar(unsurlar.filter((_, j) => j !== i))}>
                        <IconTrash size={16} />
                      </ActionIcon>
                    )}
                  </Table.Td>
                </Table.Tr>
              )
            })}
          </Table.Tbody>
        </Table>
      </Table.ScrollContainer>
      {duzenleyebilir && (
        <Group>
          <Button variant="light" leftSection={<IconPlus size={16} />} onClick={() => setUnsurlar([...unsurlar, { item: '', minPercent: 0, maxPercent: 0, points: 0 }])}>
            Unsur ekle
          </Button>
          <Button
            variant="gold"
            disabled={!gecerli}
            loading={kaydet.isPending}
            onClick={() =>
              kaydet.mutate(
                { name: ihale.name, registrationNo: ihale.registrationNo, priceDate: tarih!, bands: unsurlar.map((u) => ({ ...u, item: u.item.trim() })) },
                { onSuccess: () => basariBildir('Kaydedildi; teklif yeniden kontrol edildi.') },
              )
            }
          >
            Kaydet
          </Button>
        </Group>
      )}
    </Stack>
  )
}

function AktarModal({ ihale, onKapat }: { ihale: Ihale; onKapat: () => void }) {
  const sozlesmeler = useSozlesmeler(1, ihale.projectId)
  const aktar = useSozlesmeyeAktar(ihale.id)
  const [secili, setSecili] = useState<string | null>(null)
  const taslaklar = sozlesmeler.data?.items.filter((s) => s.durum === 'Taslak') ?? []
  return (
    <Modal opened onClose={onKapat} title="Sözleşmeye aktar">
      <Stack>
        <Text size="sm">
          Cetveldeki kalemler teklif fiyatlarıyla sözleşmeye eklenir. Sözleşme taslak kalır; inceleyip siz aktifleştirirsiniz. Aktarımdan sonra ihale belgeleri değiştirilemez.
        </Text>
        {sozlesmeler.data && !taslaklar.length ? (
          <Alert color="gold">
            Bu projede taslak sözleşme yok. Önce <Link to="/sozlesmeler">Sözleşmeler</Link> sayfasından kalemsiz bir sözleşme oluşturun.
          </Alert>
        ) : (
          <Select label="Taslak sözleşme" description="Henüz kalemi olmayan bir sözleşme seçin" data={taslaklar.map((s) => ({ value: s.id, label: `${s.sozlesmeNo} — ${s.konu}` }))} value={secili} onChange={setSecili} />
        )}
        <Button
          variant="gold"
          disabled={!secili}
          loading={aktar.isPending}
          onClick={() => aktar.mutate(secili!, { onSuccess: () => { basariBildir('Kalemler birkaç saniye içinde sözleşmede görünecek.'); onKapat() } })}
        >
          Aktar
        </Button>
      </Stack>
    </Modal>
  )
}
