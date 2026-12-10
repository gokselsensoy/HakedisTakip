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
  IconSend,
  IconTrash,
  IconX,
} from '@tabler/icons-react'
import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { dosyaIndir } from '../api/client'
import {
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
import { BosDurum, HakedisDurumRozeti, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { formatMiktar, formatOran, formatPara, formatTarih, formatYuzde, kesintiTuruEtiketi, yuvarla } from '../lib/format'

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
  const duzenlenebilir = h.durum === 'Taslak'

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
      <Breadcrumbs mb="xs">
        <Anchor component={Link} to="/sozlesmeler" size="sm">
          Sözleşmeler
        </Anchor>
        <Anchor component={Link} to={`/sozlesmeler/${s.id}`} size="sm">
          {s.sozlesmeNo}
        </Anchor>
        <Text size="sm">{h.donemNo}. Hakediş</Text>
      </Breadcrumbs>

      <SayfaBasligi
        baslik={
          <Group gap="sm">
            {h.donemNo}. Hakediş <HakedisDurumRozeti durum={h.durum} />
          </Group>
        }
        aciklama={`${s.sozlesmeNo} — ${s.konu} • ${s.taseronUnvani} • Dönem: ${formatTarih(h.donemBaslangic)} – ${formatTarih(h.donemBitis)}`}
        sag={<Aksiyonlar hakedis={h} kaydedilmemis={kaydedilmemis} />}
      />

      <Stack gap="lg">
        {h.durum === 'Taslak' && h.redNotu && (
          <Alert color="orange" icon={<IconX />} title="Bu hakediş reddedildi, düzeltip tekrar onaya gönderin">
            {h.redNotu}
          </Alert>
        )}
        {h.durum === 'Onayda' && (
          <Alert color="orange" icon={<IconSend />}>
            Hakediş onay bekliyor. Onaylanırsa kilitlenir; reddedilirse gerekçesiyle taslağa döner.
          </Alert>
        )}
        {h.durum === 'Onaylandi' && (
          <Alert color="teal" icon={<IconLock />}>
            {formatTarih(h.onaylanmaTarihi)} tarihinde onaylandı. Onaylı hakediş değiştirilemez; bir sonraki hakediş
            miktarlarını bundan devralır.
          </Alert>
        )}

        <Ozet hakedis={h} />

        <KalemlerTablosu
          hakedis={h}
          duzenlenebilir={duzenlenebilir}
          girisler={girisler}
          setGirisler={setGirisler}
          degisenler={degisenler.map((k) => ({ hakedisKalemiId: k.id, kumulatifMiktar: Number(girisler[k.id]) }))}
        />

        <SimpleGrid cols={{ base: 1, lg: 2 }}>
          <Kesintiler hakedis={h} duzenlenebilir={duzenlenebilir} />
          <Icmal hakedis={h} />
        </SimpleGrid>
      </Stack>
    </>
  )
}

// ---------------------------------------------------------------- Üst aksiyonlar

function Aksiyonlar({ hakedis: h, kaydedilmemis }: { hakedis: Hakedis; kaydedilmemis: boolean }) {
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
          Onaylanan hakediş kilitlenir ve ödemeye esas olur. Net ödenecek tutar: <b>{formatPara(h.ozet.netOdenecekTutar)}</b>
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
      {h.durum === 'Taslak' && (
        <Tooltip label="Önce miktar değişikliklerini kaydedin" disabled={!kaydedilmemis}>
          <Button
            leftSection={<IconSend size={16} />}
            onClick={() => onayaGonder.mutate(undefined, { onSuccess: () => basariBildir('Hakediş onaya gönderildi.') })}
            loading={onayaGonder.isPending}
            disabled={kaydedilmemis}
          >
            Onaya gönder
          </Button>
        </Tooltip>
      )}
      {h.durum === 'Onayda' && (
        <>
          <Button color="red" variant="light" leftSection={<IconX size={16} />} onClick={reddetModali} loading={reddet.isPending}>
            Reddet
          </Button>
          <Button color="teal" leftSection={<IconCheck size={16} />} onClick={onaylaOnayi} loading={onayla.isPending}>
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
          <Menu.Item leftSection={<IconFileSpreadsheet size={16} color="green" />} onClick={() => raporIndir('Excel')}>
            Excel olarak indir
          </Menu.Item>
          <Menu.Item leftSection={<IconFileTypePdf size={16} color="red" />} onClick={() => raporIndir('Pdf')}>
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
  const o = h.ozet
  const kesintiler = o.kdvTevkifatTutari + o.teminatKesintisi + o.digerKesintilerToplami
  return (
    <SimpleGrid cols={{ base: 2, md: 4 }}>
      <OzetKarti etiket="Bu dönem iş tutarı" deger={formatPara(o.buDonemIsTutari)} alt={`Kümülatif: ${formatPara(o.kumulatifIsTutari)}`} />
      <OzetKarti etiket={`KDV (${formatOran(o.kdvOrani)})`} deger={formatPara(o.kdvTutari)} />
      <OzetKarti etiket="Toplam kesinti" deger={formatPara(kesintiler)} alt="Tevkifat + teminat + diğer" renk="red" />
      <OzetKarti etiket="Net ödenecek" deger={formatPara(o.netOdenecekTutar)} renk="indigo" vurgulu />
    </SimpleGrid>
  )
}

function OzetKarti({ etiket, deger, alt, renk, vurgulu }: { etiket: string; deger: string; alt?: string; renk?: string; vurgulu?: boolean }) {
  return (
    <Paper withBorder p="md" bg={vurgulu ? 'indigo.0' : undefined}>
      <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
        {etiket}
      </Text>
      <Text size="xl" fw={700} c={renk}>
        {deger}
      </Text>
      {alt && (
        <Text size="xs" c="dimmed">
          {alt}
        </Text>
      )}
    </Paper>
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
          <Title order={4}>Yapılan işler</Title>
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
        <Alert color="yellow" icon={<IconAlertTriangle />} mb="sm" py="xs">
          Kaydedilmemiş değişiklikler var. Tablodaki tutarlar önizlemedir; özet ve icmal kaydettikten sonra güncellenir.
        </Alert>
      )}

      <Table.ScrollContainer minWidth={1000}>
        <Table striped verticalSpacing="xs">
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
              <Table.Th ta="right" bg="yellow.0">
                Bu dönem
              </Table.Th>
              <Table.Th ta="right" bg="yellow.0">
                Bu dönem tutarı
              </Table.Th>
              <Table.Th ta="right">Kümülatif tutar</Table.Th>
              <Table.Th w={130}>Gerçekleşme</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {satirlar.map((k) => (
              <Table.Tr key={k.id}>
                <Table.Td fw={600}>{k.pozNo}</Table.Td>
                <Table.Td>{k.tanim}</Table.Td>
                <Table.Td ta="right">{formatPara(k.birimFiyat)}</Table.Td>
                <Table.Td ta="right">
                  {formatMiktar(k.sozlesmeMiktari)} {k.birim}
                </Table.Td>
                <Table.Td ta="right">{formatMiktar(k.oncekiKumulatifMiktar)}</Table.Td>
                <Table.Td ta="right">
                  {duzenlenebilir ? (
                    <NumberInput
                      size="xs"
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
                </Table.Td>
                <Table.Td ta="right" bg="yellow.0" c={k.buDonem < 0 ? 'red' : undefined}>
                  {formatMiktar(k.buDonem)}
                </Table.Td>
                <Table.Td ta="right" bg="yellow.0" fw={600} c={k.buDonemTutar < 0 ? 'red' : undefined}>
                  {formatPara(k.buDonemTutar)}
                </Table.Td>
                <Table.Td ta="right">{formatPara(k.kumulatifTutar)}</Table.Td>
                <Table.Td>
                  <Tooltip label={formatYuzde(Math.round(k.yuzde * 100) / 100)}>
                    <Progress value={Math.min(k.yuzde, 100)} color={k.asiyor ? 'red' : k.yuzde >= 100 ? 'teal' : 'indigo'} />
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
              <Table.Th ta="right" bg="yellow.0">
                {formatPara(toplamBuDonem)}
              </Table.Th>
              <Table.Th ta="right">{formatPara(toplamKumulatif)}</Table.Th>
              <Table.Th />
            </Table.Tr>
          </Table.Tfoot>
        </Table>
      </Table.ScrollContainer>
    </Paper>
  )
}

// ---------------------------------------------------------------- Kesintiler

const kesintiTurleri = (Object.keys(kesintiTuruEtiketi) as HakedisKesintiTuru[]).map((t) => ({
  value: t,
  label: kesintiTuruEtiketi[t],
}))

function Kesintiler({ hakedis: h, duzenlenebilir }: { hakedis: Hakedis; duzenlenebilir: boolean }) {
  const ekle = useKesintiEkle(h.id)
  const sil = useKesintiSil(h.id)
  const form = useForm({
    initialValues: { tur: 'MalzemeMahsubu' as HakedisKesintiTuru, aciklama: '', tutar: '' as number | string },
    validate: {
      aciklama: (v) => (v.trim() ? null : 'Açıklama girin'),
      tutar: (v) => (Number(v) > 0 ? null : 'Tutar > 0 olmalı'),
    },
  })

  return (
    <Paper withBorder p="md">
      <Title order={4}>Diğer kesintiler</Title>
      <Text size="sm" c="dimmed" mb="sm">
        Ceza, taşerona verilen malzemenin bedeli (malzeme mahsubu), avans geri alımı gibi.
      </Text>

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
              <Select data={kesintiTurleri} allowDeselect={false} {...form.getInputProps('tur')} />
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
  const o = h.ozet
  const satirlar: [string, string, number, boolean?][] = [
    ['A', 'Kümülatif iş tutarı', o.kumulatifIsTutari],
    ['B', 'Önceki hakedişlerin iş tutarı', o.kumulatifIsTutari - o.buDonemIsTutari],
    ['C', 'Bu hakediş iş tutarı (A − B)', o.buDonemIsTutari, true],
    ['D', `KDV (${formatOran(o.kdvOrani)})`, o.kdvTutari],
    ['E', `KDV tevkifatı (KDV × ${formatOran(o.kdvTevkifatOrani)})`, o.kdvTevkifatTutari],
    ['F', `Teminat kesintisi (${formatOran(o.teminatOrani)})`, o.teminatKesintisi],
    ['G', 'Diğer kesintiler', o.digerKesintilerToplami],
    ['H', 'Net ödenecek (C + D − E − F − G)', o.netOdenecekTutar, true],
  ]
  return (
    <Paper withBorder p="md">
      <Title order={4} mb="sm">
        Hakediş icmali
      </Title>
      <Table>
        <Table.Tbody>
          {satirlar.map(([kod, aciklama, tutar, vurgulu]) => (
            <Table.Tr key={kod} bg={vurgulu ? 'indigo.0' : undefined}>
              <Table.Td w={30} c="dimmed">
                {kod}
              </Table.Td>
              <Table.Td fw={vurgulu ? 700 : undefined}>{aciklama}</Table.Td>
              <Table.Td ta="right" fw={vurgulu ? 700 : undefined}>
                {formatPara(tutar)}
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </Paper>
  )
}
