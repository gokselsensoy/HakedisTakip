import {
  ActionIcon,
  Alert,
  Anchor,
  Breadcrumbs,
  Button,
  Group,
  Menu,
  NumberInput,
  Paper,
  Progress,
  Select,
  SimpleGrid,
  Stack,
  Table,
  Text,
  Textarea,
  TextInput,
  Title,
  Tooltip,
} from '@mantine/core'
import { useForm } from '@mantine/form'
import { modals } from '@mantine/modals'
import {
  IconAlertTriangle,
  IconCheck,
  IconDeviceFloppy,
  IconDownload,
  IconFileSpreadsheet,
  IconFileTypePdf,
  IconLock,
  IconPlus,
  IconRulerMeasure,
  IconSend,
  IconTrash,
  IconX,
} from '@tabler/icons-react'
import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { dosyaIndir } from '../api/client'
import {
  useGecikmeGunuKaydet,
  useHakedis,
  useKesintiEkle,
  useKesintiSil,
  useMiktarlariKaydet,
  useOnayaGonder,
  useOnayla,
  useReddet,
  useSozlesme,
} from '../api/hooks'
import type { Hakedis, HakedisKesintiTuru, RaporFormati, Sozlesme } from '../api/types'
import { EkDosyalar } from '../components/EkDosyalar'
import { FiyatFarkiBolumu } from '../components/FiyatFarkiBolumu'
import { MetrajModal } from '../components/MetrajModal'
import { OdemeBolumu } from '../components/OdemeBolumu'
import { OnayZinciri } from '../components/OnayZinciri'
import { BosDurum, HakedisDurumRozeti, OzetKarti, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { asamaEtiketi, formatMiktar, formatPara, formatTarih, formatYuzde, kesintiTuruEtiketi, rolunAsamasi, yuvarla } from '../lib/format'
import { useKullanici, useYetki } from '../lib/oturum'

export function HakedisDetayPage() {
  const { id = '' } = useParams()
  const hakedis = useHakedis(id)
  const sozlesmeId = hakedis.data?.sozlesmeId
  const sozlesme = useSozlesme(sozlesmeId ?? '')

  return (
    <SorguDurumu yukleniyor={hakedis.isLoading || (!!sozlesmeId && sozlesme.isLoading)} hata={hakedis.error ?? sozlesme.error}>
      {hakedis.data && sozlesme.data && <HakedisDetay hakedis={hakedis.data} sozlesme={sozlesme.data} />}
    </SorguDurumu>
  )
}

const baslangicGirisleri = (h: Hakedis): Record<string, number | string> =>
  Object.fromEntries(h.kalemler.map((k) => [k.id, k.kumulatifMiktar]))

function HakedisDetay({ hakedis: h, sozlesme: s }: { hakedis: Hakedis; sozlesme: Sozlesme }) {
  const taslak = h.durum === 'Taslak'
  const miktarGirebilir = useYetki('EnterQuantities') && taslak
  const kesintiGirebilir = useYetki('EditDeductions') && taslak

  // Kümülatif miktar girişleri (kalem id -> girilen değer). Sunucudan yeni veri gelince (kayıt, onay...)
  // sıfırlanır; bunu effect yerine render sırasında yapmak gereksiz ikinci render'ı önler.
  const [girisler, setGirisler] = useState(() => baslangicGirisleri(h))
  const [sonVeri, setSonVeri] = useState(h)
  if (sonVeri !== h) {
    setSonVeri(h)
    setGirisler(baslangicGirisleri(h))
  }

  const degisenler = h.kalemler.filter((k) => Number(girisler[k.id] ?? k.kumulatifMiktar) !== k.kumulatifMiktar)
  const kaydedilmemis = degisenler.length > 0

  return (
    <>

      <SayfaBasligi
        ust={
          <Breadcrumbs separator="/" separatorMargin={6}>
            <Anchor component={Link} to="/sozlesmeler" size="sm">
              Sözleşmeler
            </Anchor>
            <Anchor component={Link} to={`/sozlesmeler/${s.id}`} size="sm">
              {s.sozlesmeNo}
            </Anchor>
            <Text size="sm">{h.donemNo}. Hakediş</Text>
          </Breadcrumbs>
        }
        baslik={
          <Group gap="sm">
            {h.donemNo}. {h.kesin ? 'Kesin hakediş' : 'Hakediş'} <HakedisDurumRozeti durum={h.durum} />
          </Group>
        }
        aciklama={`${s.sozlesmeNo} — ${s.konu} • ${s.taseronUnvani} • Dönem: ${formatTarih(h.donemBaslangic)} – ${formatTarih(h.donemBitis)}`}
        sag={<Aksiyonlar hakedis={h} kaydedilmemis={kaydedilmemis} />}
      />

      <Stack gap="lg">
        {h.durum === 'Taslak' && h.redNotu && (
          <Alert color="red" radius="md" icon={<IconX />} title="Bu hakediş reddedildi, düzeltip tekrar onaya gönderin">
            {h.redNotu}
          </Alert>
        )}
        {h.durum === 'Onayda' && (
          <Alert color="gold" radius="md" icon={<IconSend />}>
            {h.bekleyenAsama && asamaEtiketi[h.bekleyenAsama]} onayı bekleniyor. Son aşama da onaylayınca hakediş kilitlenir; reddedilirse
            gerekçesiyle taslağa döner.
          </Alert>
        )}
        {h.durum === 'Onaylandi' && (
          <Alert color="olive" radius="md" icon={<IconLock />}>
            {formatTarih(h.onaylanmaTarihi)} tarihinde onaylandı. Onaylı hakediş değiştirilemez;{' '}
            {h.kesin ? 'kesin hakediş olduğu için sözleşmenin hesabı kapandı.' : 'bir sonraki hakediş miktarlarını bundan devralır.'}
          </Alert>
        )}

        <Ozet hakedis={h} />
        {h.durum === 'Onaylandi' && <OdemeBolumu hakedis={h} />}
        {h.icmal.uyarilar.length > 0 && (
          <Alert color="gold" radius="md" icon={<IconAlertTriangle />} title="Hesap notları">
            <Stack gap={4}>
              {h.icmal.uyarilar.map((u) => (
                <Text key={u} size="sm">
                  {u}
                </Text>
              ))}
            </Stack>
          </Alert>
        )}

        <KalemlerTablosu
          hakedis={h}
          duzenlenebilir={miktarGirebilir}
          girisler={girisler}
          setGirisler={setGirisler}
          degisenler={degisenler.map((k) => ({ hakedisKalemiId: k.id, kumulatifMiktar: Number(girisler[k.id]) }))}
        />

        <SimpleGrid cols={{ base: 1, lg: 2 }}>
          <Kesintiler hakedis={h} duzenlenebilir={kesintiGirebilir} />
          <Icmal hakedis={h} />
        </SimpleGrid>
        {h.fiyatFarkiVar && <FiyatFarkiBolumu hakedis={h} />}
        <SimpleGrid cols={{ base: 1, lg: 2 }}>
          <OnayZinciri hakedis={h} />
          <EkDosyalar hakedis={h} />
        </SimpleGrid>
      </Stack>
    </>
  )
}

// ---------------------------------------------------------------- Üst aksiyonlar

function Aksiyonlar({ hakedis: h, kaydedilmemis }: { hakedis: Hakedis; kaydedilmemis: boolean }) {
  const gonderebilir = useYetki('EditPayments')
  const kullanici = useKullanici()
  const onaylayabilir =
    useYetki('ApprovePayments') && (kullanici.role === 'Admin' || (!!h.bekleyenAsama && rolunAsamasi[kullanici.role] === h.bekleyenAsama))
  const sonAsama = h.bekleyenAsama === h.onayAsamalari[h.onayAsamalari.length - 1]
  const onayaGonder = useOnayaGonder(h.id)
  const onayla = useOnayla(h.id)
  const reddet = useReddet(h.id)
  const [indiriliyor, setIndiriliyor] = useState<RaporFormati | null>(null)

  const raporIndir = async (format: RaporFormati) => {
    setIndiriliyor(format)
    try {
      await dosyaIndir(`/hakedisler/${h.id}/rapor?format=${format}`, `hakedis-${h.donemNo}.${format === 'Excel' ? 'xlsx' : 'pdf'}`)
    } catch (e) {
      hataBildir(e)
    } finally {
      setIndiriliyor(null)
    }
  }

  const onaylaOnayi = () =>
    modals.openConfirmModal({
      title: `${h.donemNo}. hakediş onaylansın mı?`,
      children: (
        <Text size="sm">
          {sonAsama
            ? 'Bu son onaydır: hakediş kilitlenir ve ödemeye esas olur.'
            : `${h.bekleyenAsama ? asamaEtiketi[h.bekleyenAsama] : ''} onayı verilir ve hakediş sonraki aşamaya geçer.`}{' '}
          Net ödenecek tutar: <b>{formatPara(h.icmal.netOdenecekTutar)}</b>
        </Text>
      ),
      labels: { confirm: 'Onayla', cancel: 'Vazgeç' },
      confirmProps: { color: 'teal' },
      onConfirm: () => onayla.mutate(undefined, { onSuccess: () => basariBildir('Hakediş onaylandı.') }),
    })

  const reddetModali = () =>
    modals.open({
      title: 'Hakedişi reddet',
      children: (
        <ReddetFormu
          onGonder={(not) =>
            reddet.mutate(not, {
              onSuccess: () => {
                modals.closeAll()
                basariBildir('Hakediş taslağa döndürüldü.')
              },
            })
          }
        />
      ),
    })

  return (
    <>
      {h.durum === 'Taslak' && gonderebilir && (
        <Tooltip label="Önce miktar değişikliklerini kaydedin" disabled={!kaydedilmemis}>
          <Button
            variant="gold"
            leftSection={<IconSend size={16} />}
            onClick={() => onayaGonder.mutate(undefined, { onSuccess: () => basariBildir('Hakediş onaya gönderildi.') })}
            loading={onayaGonder.isPending}
            disabled={kaydedilmemis}
          >
            Onaya gönder
          </Button>
        </Tooltip>
      )}
      {h.durum === 'Onayda' && onaylayabilir && (
        <>
          <Button color="red" variant="light" leftSection={<IconX size={16} />} onClick={reddetModali} loading={reddet.isPending}>
            Reddet
          </Button>
          <Button leftSection={<IconCheck size={16} />} onClick={onaylaOnayi} loading={onayla.isPending}>
            Onayla
          </Button>
        </>
      )}
      <Menu position="bottom-end">
        <Menu.Target>
          <Button variant="default" leftSection={<IconDownload size={16} />} loading={indiriliyor !== null}>
            Rapor
          </Button>
        </Menu.Target>
        <Menu.Dropdown>
          <Menu.Item leftSection={<IconFileSpreadsheet size={16} color="var(--hk-success)" />} onClick={() => raporIndir('Excel')}>
            Excel olarak indir
          </Menu.Item>
          <Menu.Item leftSection={<IconFileTypePdf size={16} color="var(--hk-danger)" />} onClick={() => raporIndir('Pdf')}>
            PDF olarak indir
          </Menu.Item>
        </Menu.Dropdown>
      </Menu>
    </>
  )
}

function ReddetFormu({ onGonder }: { onGonder: (not: string) => void }) {
  const [not, setNot] = useState('')
  return (
    <Stack>
      <Textarea
        label="Red gerekçesi"
        description="Taşeron bu notu görerek hakedişi düzeltir."
        placeholder="Ör. Beton metrajı şantiye ölçümüyle uyuşmuyor, 2. blok tekrar ölçülecek."
        autosize
        minRows={3}
        value={not}
        onChange={(e) => setNot(e.currentTarget.value)}
        data-autofocus
      />
      <Group justify="flex-end">
        <Button color="red" disabled={!not.trim()} onClick={() => onGonder(not.trim())}>
          Reddet
        </Button>
      </Group>
    </Stack>
  )
}

// ---------------------------------------------------------------- Özet kartları

function Ozet({ hakedis: h }: { hakedis: Hakedis }) {
  const o = h.icmal
  return (
    <SimpleGrid cols={{ base: 1, xs: 2, xl: 4 }}>
      <OzetKarti etiket="Bu dönem iş tutarı" deger={formatPara(o.buDonemIsTutari)} alt={`Kümülatif: ${formatPara(o.kumulatifIsTutari)}`} />
      <OzetKarti etiket="Tahakkuk (iş + KDV)" deger={formatPara(o.tahakkukTutari)} alt={`KDV: ${formatPara(o.kdvTutari)}`} />
      <OzetKarti
        etiket="Toplam kesinti"
        deger={formatPara(o.toplamKesinti)}
        alt={h.profil.mod === 'Kamu' ? 'Stopaj, damga, tevkifat, teminat…' : 'Tevkifat, teminat ve diğer'}
        tur="kesinti"
      />
      <OzetKarti etiket="Ödenecek" deger={formatPara(o.netOdenecekTutar)} alt="Tahakkuk − kesintiler" tur="hero" />
    </SimpleGrid>
  )
}

// ---------------------------------------------------------------- Kalemler (miktar girişi)

function KalemlerTablosu({
  hakedis: h,
  duzenlenebilir,
  girisler,
  setGirisler,
  degisenler,
}: {
  hakedis: Hakedis
  duzenlenebilir: boolean
  girisler: Record<string, number | string>
  setGirisler: (fn: (onceki: Record<string, number | string>) => Record<string, number | string>) => void
  degisenler: { hakedisKalemiId: string; kumulatifMiktar: number }[]
}) {
  const kaydet = useMiktarlariKaydet(h.id)
  const [metrajKalemi, setMetrajKalemi] = useState<string | null>(null)
  const metrajAdedi = (id: string) => h.metrajSatirlari.filter((m) => m.hakedisKalemiId === id).length
  const acikKalem = h.kalemler.find((k) => k.id === metrajKalemi)

  // Kaydedilmemiş girişlerle anlık önizleme (asıl hesap kayıttan sonra sunucuda yapılır).
  const satirlar = useMemo(
    () =>
      h.kalemler.map((k) => {
        const kumulatif = Number(girisler[k.id] ?? k.kumulatifMiktar) || 0
        const kumulatifTutar = yuvarla(kumulatif * k.birimFiyat)
        return {
          ...k,
          kumulatif,
          buDonem: kumulatif - k.oncekiKumulatifMiktar,
          buDonemTutar: kumulatifTutar - k.oncekiTutar,
          kumulatifTutar,
          yuzde: k.sozlesmeMiktari ? (kumulatif / k.sozlesmeMiktari) * 100 : 0,
          asiyor: kumulatif > k.sozlesmeMiktari,
        }
      }),
    [h.kalemler, girisler],
  )
  const toplamBuDonem = satirlar.reduce((t, s) => t + s.buDonemTutar, 0)
  const toplamKumulatif = satirlar.reduce((t, s) => t + s.kumulatifTutar, 0)
  const hataVar = satirlar.some((s) => s.asiyor || s.kumulatif < 0)

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <div>
          <Title order={4} className="hk-section-title">Yapılan işler</Title>
          {duzenlenebilir && (
            <Text size="sm" c="dimmed">
              Her kalem için işin başından bu dönem sonuna kadar yapılan <b>toplam (kümülatif)</b> miktarı girin. Bu
              dönem miktarı otomatik hesaplanır.
            </Text>
          )}
        </div>
        {duzenlenebilir && (
          <Group gap="xs">
            {degisenler.length > 0 && (
              <Button variant="subtle" color="gray" onClick={() => setGirisler(() => baslangicGirisleri(h))}>
                Vazgeç
              </Button>
            )}
            <Button
              variant="gold"
              leftSection={<IconDeviceFloppy size={16} />}
              disabled={degisenler.length === 0 || hataVar}
              loading={kaydet.isPending}
              onClick={() => kaydet.mutate(degisenler, { onSuccess: () => basariBildir('Miktarlar kaydedildi.') })}
            >
              Miktarları kaydet{degisenler.length > 0 ? ` (${degisenler.length})` : ''}
            </Button>
          </Group>
        )}
      </Group>

      {degisenler.length > 0 && (
        <Alert color="red" radius="md" icon={<IconAlertTriangle />} mb="sm" py="xs">
          Kaydedilmemiş değişiklikler var. Tablodaki tutarlar önizlemedir; özet ve icmal kaydettikten sonra güncellenir.
        </Alert>
      )}

      <Table.ScrollContainer minWidth={1000}>
        <Table verticalSpacing="xs">
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Poz no</Table.Th>
              <Table.Th>Tanım</Table.Th>
              <Table.Th ta="right">Birim fiyat</Table.Th>
              <Table.Th ta="right">Sözleşme</Table.Th>
              <Table.Th ta="right">Önceki</Table.Th>
              <Table.Th ta="right" w={160}>
                Kümülatif
              </Table.Th>
              <Table.Th ta="right" className="hk-donem">
                Bu dönem
              </Table.Th>
              <Table.Th ta="right" className="hk-donem">
                Bu dönem tutarı
              </Table.Th>
              <Table.Th ta="right">Kümülatif tutar</Table.Th>
              <Table.Th w={110}>Gerçekleşme</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {satirlar.map((k) => (
              <Table.Tr key={k.id}>
                <Table.Td fw={600}>{k.pozNo}</Table.Td>
                <Table.Td miw={150}>{k.tanim}</Table.Td>
                <Table.Td ta="right">{formatPara(k.birimFiyat)}</Table.Td>
                <Table.Td ta="right">
                  {formatMiktar(k.sozlesmeMiktari)} {k.birim}
                </Table.Td>
                <Table.Td ta="right">{formatMiktar(k.oncekiKumulatifMiktar)}</Table.Td>
                <Table.Td ta="right">
                  {duzenlenebilir && !metrajAdedi(k.id) ? (
                    <NumberInput
                      size="xs"
                      miw={110}
                      value={girisler[k.id] ?? ''}
                      onChange={(v) => setGirisler((o) => ({ ...o, [k.id]: v }))}
                      min={0}
                      thousandSeparator="."
                      decimalSeparator=","
                      decimalScale={3}
                      hideControls
                      rightSection={<Text size="xs" c="dimmed">{k.birim}</Text>}
                      rightSectionWidth={40}
                      rightSectionPointerEvents="none"
                      error={k.asiyor ? `En fazla ${formatMiktar(k.sozlesmeMiktari)}` : undefined}
                      styles={{ input: { textAlign: 'right' } }}
                    />
                  ) : (
                    <Text fw={600} size="sm">
                      {formatMiktar(k.kumulatif)} {k.birim}
                    </Text>
                  )}
                  {(duzenlenebilir || metrajAdedi(k.id) > 0) && (
                    <Button
                      size="compact-xs"
                      variant="subtle"
                      leftSection={<IconRulerMeasure size={12} />}
                      disabled={degisenler.length > 0}
                      onClick={() => setMetrajKalemi(k.id)}
                    >
                      Metraj{metrajAdedi(k.id) > 0 && ` (${metrajAdedi(k.id)})`}
                    </Button>
                  )}
                </Table.Td>
                <Table.Td ta="right" className="hk-donem" c={k.buDonem < 0 ? 'red' : undefined}>
                  {formatMiktar(k.buDonem)}
                </Table.Td>
                <Table.Td ta="right" className="hk-donem" fw={600} c={k.buDonemTutar < 0 ? 'red' : undefined}>
                  {formatPara(k.buDonemTutar)}
                </Table.Td>
                <Table.Td ta="right">{formatPara(k.kumulatifTutar)}</Table.Td>
                <Table.Td>
                  <Tooltip label={formatYuzde(Math.round(k.yuzde * 100) / 100)}>
                    <Progress value={Math.min(k.yuzde, 100)} color={k.asiyor ? 'red' : k.yuzde >= 100 ? 'olive.6' : 'gold.5'} />
                  </Tooltip>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
          <Table.Tfoot>
            <Table.Tr>
              <Table.Th colSpan={7} ta="right">
                Toplam
              </Table.Th>
              <Table.Th ta="right" className="hk-donem">
                {formatPara(toplamBuDonem)}
              </Table.Th>
              <Table.Th ta="right">{formatPara(toplamKumulatif)}</Table.Th>
              <Table.Th />
            </Table.Tr>
          </Table.Tfoot>
        </Table>
      </Table.ScrollContainer>
      {acikKalem && <MetrajModal hakedis={h} kalem={acikKalem} duzenlenebilir={duzenlenebilir} onKapat={() => setMetrajKalemi(null)} />}
    </Paper>
  )
}

// ---------------------------------------------------------------- Kesintiler

const kesintiTurleri = (Object.keys(kesintiTuruEtiketi) as HakedisKesintiTuru[]).map((t) => ({
  value: t,
  label: kesintiTuruEtiketi[t],
}))

function GecikmeGunu({ hakedis: h }: { hakedis: Hakedis }) {
  const duzenlenebilir = useYetki('EditPayments') && h.durum === 'Taslak'
  const kaydet = useGecikmeGunuKaydet(h.id)
  const [gun, setGun] = useState<number | string>(h.gecikmeGunu)
  if (!h.profil.gunlukGecikmeCezasiOrani) return null
  const binde = (h.profil.gunlukGecikmeCezasiOrani * 1000).toLocaleString('tr-TR')
  return (
    <Group gap="xs" align="flex-end" mb="md">
      <NumberInput
        label="Bu dönem gecikme günü"
        description={`Günlük binde ${binde} × ilk sözleşme bedeli. Önceki dönemlerde: ${h.oncekiGecikmeGunu} gün`}
        min={0}
        max={3650}
        allowDecimal={false}
        disabled={!duzenlenebilir}
        value={gun}
        onChange={setGun}
        style={{ flex: 1 }}
      />
      {duzenlenebilir && (
        <Button
          variant="light"
          disabled={Number(gun) === h.gecikmeGunu}
          loading={kaydet.isPending}
          onClick={() => kaydet.mutate(Number(gun) || 0, { onSuccess: () => basariBildir('Gecikme günü kaydedildi.') })}
        >
          Kaydet
        </Button>
      )}
    </Group>
  )
}

function Kesintiler({ hakedis: h, duzenlenebilir }: { hakedis: Hakedis; duzenlenebilir: boolean }) {
  const ekle = useKesintiEkle(h.id)
  const sil = useKesintiSil(h.id)
  const turler = h.profil.avansTutari ? kesintiTurleri.filter((t) => t.value !== 'AvansMahsubu') : kesintiTurleri
  const form = useForm({
    initialValues: { tur: 'MalzemeMahsubu' as HakedisKesintiTuru, aciklama: '', tutar: '' as number | string },
    validate: {
      aciklama: (v) => (v.trim() ? null : 'Açıklama girin'),
      tutar: (v) => (Number(v) > 0 ? null : 'Tutar > 0 olmalı'),
    },
  })

  return (
    <Paper withBorder p="md">
      <Title order={4} className="hk-section-title">Elle girilen kesintiler</Title>
      <Text size="sm" c="dimmed" mb="sm">
        Stopaj, damga, tevkifat, teminat{h.profil.avansTutari ? ', avans mahsubu' : ''} ve gecikme cezası sözleşmedeki kurallardan
        otomatik hesaplanır. Buraya malzeme mahsubu, SGK/vergi borcu, İSG cezası gibi kalemleri girin.
      </Text>
      <GecikmeGunu hakedis={h} />

      {h.kesintiler.length ? (
        <Table>
          <Table.Tbody>
            {h.kesintiler.map((k) => (
              <Table.Tr key={k.id}>
                <Table.Td>
                  <Text size="sm" fw={600}>
                    {kesintiTuruEtiketi[k.tur]}
                  </Text>
                  <Text size="xs" c="dimmed">
                    {k.aciklama}
                  </Text>
                </Table.Td>
                <Table.Td ta="right">{formatPara(k.tutar)}</Table.Td>
                {duzenlenebilir && (
                  <Table.Td w={40}>
                    <ActionIcon color="red" variant="subtle" onClick={() => sil.mutate(k.id)} loading={sil.isPending && sil.variables === k.id}>
                      <IconTrash size={16} />
                    </ActionIcon>
                  </Table.Td>
                )}
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      ) : (
        <BosDurum>Kesinti yok.</BosDurum>
      )}

      {duzenlenebilir && (
        <form onSubmit={form.onSubmit((d) => ekle.mutate({ tur: d.tur, aciklama: d.aciklama.trim(), tutar: Number(d.tutar) }, { onSuccess: () => form.reset() }))}>
          <Stack gap="xs" mt="md">
            <Group grow gap="xs" align="flex-start">
              <Select data={turler} allowDeselect={false} {...form.getInputProps('tur')} />
              <NumberInput placeholder="Tutar ₺" thousandSeparator="." decimalSeparator="," decimalScale={2} min={0} hideControls {...form.getInputProps('tutar')} />
            </Group>
            <Group gap="xs" align="flex-start">
              <TextInput placeholder="Açıklama (ör. Şantiyeye verilen çimento)" style={{ flex: 1 }} {...form.getInputProps('aciklama')} />
              <Button type="submit" variant="light" leftSection={<IconPlus size={16} />} loading={ekle.isPending}>
                Ekle
              </Button>
            </Group>
          </Stack>
        </form>
      )}
    </Paper>
  )
}

// ---------------------------------------------------------------- İcmal

function Icmal({ hakedis: h }: { hakedis: Hakedis }) {
  // Satırlar backend'deki hesap motorundan gelir; raporlarla birebir aynıdır, burada hiçbir tutar hesaplanmaz.
  return (
    <Paper withBorder p="md">
      <Title order={4} className="hk-section-title" mb="sm">
        Hakediş icmali
      </Title>
      <Table>
        <Table.Tbody>
          {h.icmal.satirlar.map((s) => {
            const vurgulu = s.tur === 'AraToplam' || s.tur === 'Sonuc'
            const bilgi = s.tur === 'Bilgi'
            return (
              <Table.Tr key={s.kod} className={vurgulu ? 'hk-vurgu' : undefined}>
                <Table.Td w={30} c="dimmed">
                  {s.kod}
                </Table.Td>
                <Table.Td fw={vurgulu ? 700 : undefined} c={bilgi ? 'dimmed' : undefined} fs={bilgi ? 'italic' : undefined}>
                  {s.aciklama}
                </Table.Td>
                <Table.Td ta="right" fw={vurgulu ? 700 : undefined} c={bilgi ? 'dimmed' : s.tur === 'Kesinti' ? 'red.8' : undefined}>
                  {s.tur === 'Kesinti' && s.tutar > 0 ? '− ' : ''}
                  {formatPara(s.tutar)}
                </Table.Td>
              </Table.Tr>
            )
          })}
        </Table.Tbody>
      </Table>
    </Paper>
  )
}
