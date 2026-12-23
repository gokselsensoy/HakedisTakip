import {
  Button,
  Divider,
  Group,
  Modal,
  NumberInput,
  Pagination,
  Paper,
  SegmentedControl,
  Select,
  SimpleGrid,
  Stack,
  Switch,
  Table,
  Text,
  TextInput,
} from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useDisclosure } from '@mantine/hooks'
import { IconPlus } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useProjeler, useSozlesmeler, useSozlesmeOlustur, useTaseronlar } from '../api/hooks'
import { BosDurum, SayfaBasligi, SorguDurumu, SozlesmeDurumRozeti } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import type { AliciTuru, HesapModu } from '../api/types'
import { formatPara, formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'

export function SozlesmelerPage() {
  const navigate = useNavigate()
  const duzenleyebilir = useYetki('ManageContracts')
  const [sayfa, setSayfa] = useState(1)
  const [projeId, setProjeId] = useState<string | null>(null)
  const sorgu = useSozlesmeler(sayfa, projeId)
  const projeler = useProjeler(1, undefined, 100)
  const [modalAcik, modal] = useDisclosure()

  const projeAdi = (id: string) => projeler.data?.items.find((p) => p.id === id)?.name ?? '—'

  return (
    <>
      <SayfaBasligi
        baslik="Sözleşmeler"
        aciklama="Taşeron sözleşmeleri ve hakedişleri. Hakedişleri görmek için bir sözleşme seçin."
        sag={
          duzenleyebilir && (
            <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={modal.open}>
              Yeni sözleşme
            </Button>
          )
        }
      />

      <Paper withBorder p="md">
        <Select
          placeholder="Tüm projeler"
          data={projeler.data?.items.map((p) => ({ value: p.id, label: `${p.code} — ${p.name}` })) ?? []}
          value={projeId}
          onChange={(v) => {
            setProjeId(v)
            setSayfa(1)
          }}
          clearable
          searchable
          mb="md"
          maw={360}
        />
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.items.length ? (
            <Table highlightOnHover>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Sözleşme no</Table.Th>
                  <Table.Th>Konu</Table.Th>
                  <Table.Th>Proje</Table.Th>
                  <Table.Th>Taşeron</Table.Th>
                  <Table.Th>Tarih</Table.Th>
                  <Table.Th ta="right">Sözleşme bedeli</Table.Th>
                  <Table.Th>Durum</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {sorgu.data.items.map((s) => (
                  <Table.Tr key={s.id} style={{ cursor: 'pointer' }} onClick={() => navigate(`/sozlesmeler/${s.id}`)}>
                    <Table.Td fw={600}>{s.sozlesmeNo}</Table.Td>
                    <Table.Td>{s.konu}</Table.Td>
                    <Table.Td>{projeAdi(s.projeId)}</Table.Td>
                    <Table.Td>{s.taseronUnvani}</Table.Td>
                    <Table.Td>{formatTarih(s.sozlesmeTarihi)}</Table.Td>
                    <Table.Td ta="right">{formatPara(s.sozlesmeBedeli)}</Table.Td>
                    <Table.Td>
                      <SozlesmeDurumRozeti durum={s.durum} />
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          ) : (
            <BosDurum>Henüz sözleşme yok.</BosDurum>
          )}
          {(sorgu.data?.totalPages ?? 0) > 1 && (
            <Group justify="center" mt="md">
              <Pagination value={sayfa} onChange={setSayfa} total={sorgu.data!.totalPages} />
            </Group>
          )}
        </SorguDurumu>
      </Paper>

      <Modal opened={modalAcik} onClose={modal.close} title="Yeni sözleşme" size="lg">
        <SozlesmeFormu
          onKaydedildi={(id) => {
            modal.close()
            navigate(`/sozlesmeler/${id}`)
          }}
        />
      </Modal>
    </>
  )
}

/** Yapım işlerinde KDV tevkifatı 4/10 (kod 601). Diğer oran/kodlar bu ürünün kapsamı dışında. */
const tevkifatSecenekleri = [
  { value: '0', label: 'Tevkifat yok' },
  { value: '0.4', label: '4/10 — yapım işleri (kod 601)' },
]

const stopajSecenekleri = [
  { value: '0', label: 'Yok (iş aynı takvim yılında bitiyor)' },
  { value: '0.05', label: '%5 — yıllara yaygın inşaat' },
  { value: '0.01', label: '%1 — raylı sistem, gemi, nükleer santral' },
]

const aliciSecenekleri: { value: AliciTuru; label: string }[] = [
  { value: 'DigerKdvMukellefi', label: 'Diğer KDV mükellefi (5 M TL eşiği)' },
  { value: 'BelirlenmisAlici', label: 'Belirlenmiş alıcı (eşiksiz)' },
]

const isArtisiSecenekleri = [
  { value: '0', label: 'Sınır yok' },
  { value: '0.2', label: '%20 — birim fiyatlı kamu işi' },
  { value: '0.1', label: '%10 — anahtar teslim götürü' },
]

interface SozlesmeFormDegerleri {
  projeId: string | null
  taseronId: string | null
  sozlesmeNo: string
  konu: string
  sozlesmeTarihi: string | null
  mod: HesapModu
  aliciTuru: AliciTuru
  kdvYuzde: number | string
  tevkifat: string
  teminatYuzde: number | string
  stopaj: string
  damgaAcik: boolean
  avansTutari: number | string
  gunlukCezaBinde: number | string
  cezaTavaniYuzde: number | string
  fiyatFarkiTeminatYuzde: number
  isArtisiLimiti: string
}

/** Mod değişince mevzuattaki tipik değerler önerilir; kullanıcı her birini değiştirebilir. Kaynak: docs/hesap-kurallari.md */
const modVarsayilanlari: Record<HesapModu, Partial<SozlesmeFormDegerleri>> = {
  Ozel: { aliciTuru: 'DigerKdvMukellefi', teminatYuzde: 5, stopaj: '0', damgaAcik: false, cezaTavaniYuzde: 0, fiyatFarkiTeminatYuzde: 0, isArtisiLimiti: '0' },
  Kamu: { aliciTuru: 'BelirlenmisAlici', teminatYuzde: 3, stopaj: '0.05', damgaAcik: true, cezaTavaniYuzde: 15, fiyatFarkiTeminatYuzde: 6, isArtisiLimiti: '0.2' },
}

const DAMGA_BINDE_948 = 0.00948

function SozlesmeFormu({ onKaydedildi }: { onKaydedildi: (id: string) => void }) {
  const olustur = useSozlesmeOlustur()
  const projeler = useProjeler(1, undefined, 100)
  const taseronlar = useTaseronlar(1, undefined, 100)

  const form = useForm<SozlesmeFormDegerleri>({
    initialValues: {
      projeId: null,
      taseronId: null,
      sozlesmeNo: '',
      konu: '',
      sozlesmeTarihi: dayjs().format('YYYY-MM-DD'),
      mod: 'Ozel',
      aliciTuru: 'DigerKdvMukellefi',
      kdvYuzde: 20,
      tevkifat: '0.4',
      teminatYuzde: 5,
      stopaj: '0',
      damgaAcik: false,
      avansTutari: 0,
      gunlukCezaBinde: 0,
      cezaTavaniYuzde: 0,
      fiyatFarkiTeminatYuzde: 0,
      isArtisiLimiti: '0',
    },
    validate: {
      projeId: (v) => (v ? null : 'Proje seçin'),
      taseronId: (v) => (v ? null : 'Taşeron seçin'),
      sozlesmeNo: (v) => (v.trim() ? null : 'Sözleşme no zorunludur'),
      konu: (v) => (v.trim() ? null : 'Konu zorunludur'),
      sozlesmeTarihi: (v) => (v ? null : 'Tarih seçin'),
    },
  })

  const kamu = form.values.mod === 'Kamu'

  return (
    <form
      onSubmit={form.onSubmit((d) =>
        olustur.mutate(
          {
            projeId: d.projeId!,
            taseronId: d.taseronId!,
            sozlesmeNo: d.sozlesmeNo.trim(),
            konu: d.konu.trim(),
            sozlesmeTarihi: d.sozlesmeTarihi!,
            // Formda yüzde/binde girilir, API ondalık oran bekler: %20 -> 0.20, binde 0,6 -> 0.0006
            profil: {
              mod: d.mod,
              kdvOrani: Number(d.kdvYuzde) / 100,
              aliciTuru: d.mod === 'Kamu' ? 'BelirlenmisAlici' : d.aliciTuru,
              kdvTevkifatOrani: Number(d.tevkifat),
              tevkifatKodu: '601',
              tevkifatEsigiKdvDahil: 5_000_000,
              stopajOrani: Number(d.stopaj),
              damgaVergisiOrani: d.damgaAcik ? DAMGA_BINDE_948 : 0,
              teminatOrani: Number(d.teminatYuzde) / 100,
              avansTutari: Number(d.avansTutari) || 0,
              avansMahsupKatsayisi: 1.5,
              gunlukGecikmeCezasiOrani: (Number(d.gunlukCezaBinde) || 0) / 1000,
              gecikmeCezasiTavanOrani: (Number(d.cezaTavaniYuzde) || 0) / 100,
              fiyatFarkiTeminatOrani: d.fiyatFarkiTeminatYuzde / 100,
              isArtisiLimitOrani: Number(d.isArtisiLimiti),
            },
          },
          {
            onSuccess: (id) => {
              basariBildir('Sözleşme oluşturuldu. Şimdi iş kalemlerini ekleyin.')
              onKaydedildi(id)
            },
          },
        ),
      )}
    >
      <Stack>
        <SimpleGrid cols={2}>
          <Select
            label="Proje"
            withAsterisk
            searchable
            data={projeler.data?.items.map((p) => ({ value: p.id, label: `${p.code} — ${p.name}` })) ?? []}
            {...form.getInputProps('projeId')}
          />
          <Select
            label="Taşeron / yüklenici"
            withAsterisk
            searchable
            data={taseronlar.data?.items.map((t) => ({ value: t.id, label: t.unvan })) ?? []}
            {...form.getInputProps('taseronId')}
          />
          <TextInput label="Sözleşme no" placeholder="TS-001" withAsterisk {...form.getInputProps('sozlesmeNo')} />
          <DateInput label="Sözleşme tarihi" valueFormat="DD.MM.YYYY" withAsterisk {...form.getInputProps('sozlesmeTarihi')} />
        </SimpleGrid>
        <TextInput label="Konu" placeholder="Kaba inşaat işleri" withAsterisk {...form.getInputProps('konu')} />

        <Divider label="Hakediş hesap kuralları" labelPosition="left" />
        <SegmentedControl
          data={[
            { value: 'Ozel', label: 'Özel sektör taşeron' },
            { value: 'Kamu', label: 'Kamu yapım işi' },
          ]}
          value={form.values.mod}
          onChange={(v) => form.setValues({ mod: v as HesapModu, ...modVarsayilanlari[v as HesapModu] })}
        />
        <SimpleGrid cols={3}>
          <NumberInput label="KDV oranı" prefix="%" min={0} max={100} {...form.getInputProps('kdvYuzde')} />
          <Select label="KDV tevkifatı" data={tevkifatSecenekleri} allowDeselect={false} {...form.getInputProps('tevkifat')} />
          <Select
            label="Alıcı türü"
            description={kamu ? 'Kamu idaresi belirlenmiş alıcıdır' : 'Eşik: KDV dahil sözleşme bedeli'}
            data={aliciSecenekleri}
            allowDeselect={false}
            disabled={kamu}
            {...form.getInputProps('aliciTuru')}
          />
          <NumberInput
            label="Teminat kesintisi"
            description={kamu ? 'Kamu ara hakedişlerinde %3' : 'Sözleşmeye göre, genelde %5–10'}
            prefix="%"
            min={0}
            max={100}
            decimalScale={2}
            {...form.getInputProps('teminatYuzde')}
          />
          <Select label="Gelir/kurumlar stopajı" data={stopajSecenekleri} allowDeselect={false} {...form.getInputProps('stopaj')} />
          <Switch
            mt={28}
            label="Damga vergisi (binde 9,48)"
            {...form.getInputProps('damgaAcik', { type: 'checkbox' })}
          />
          <NumberInput
            label="Avans tutarı (₺, KDV hariç)"
            description="Mahsup oranı = avans oranı × 1,5"
            min={0}
            thousandSeparator="."
            decimalSeparator=","
            {...form.getInputProps('avansTutari')}
          />
          <NumberInput
            label="Günlük gecikme cezası"
            description="İlk sözleşme bedelinin binde kaçı"
            prefix="‰ "
            min={0}
            max={1000}
            decimalScale={3}
            decimalSeparator=","
            {...form.getInputProps('gunlukCezaBinde')}
          />
          <NumberInput
            label="Ceza tavanı"
            description="0 = tavan yok"
            prefix="%"
            min={0}
            max={100}
            {...form.getInputProps('cezaTavaniYuzde')}
          />
          <Select
            label="İş artışı sınırı"
            description="İlk sözleşme bedeline göre"
            data={isArtisiSecenekleri}
            allowDeselect={false}
            {...form.getInputProps('isArtisiLimiti')}
          />
        </SimpleGrid>
        <Text size="xs" c="dimmed">
          Oranlar ikincil kaynaklara dayanır; resmi kullanımdan önce mali müşavirinize teyit ettirin.
        </Text>
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={olustur.isPending}>
            Sözleşmeyi oluştur
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
