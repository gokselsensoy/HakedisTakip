import {
  ActionIcon,
  Alert,
  Anchor,
  Autocomplete,
  Breadcrumbs,
  Button,
  Checkbox,
  Group,
  Modal,
  NumberInput,
  Paper,
  SimpleGrid,
  Stack,
  Table,
  Text,
  TextInput,
  Title,
  Tooltip,
} from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { useForm } from '@mantine/form'
import { useDebouncedValue, useDisclosure } from '@mantine/hooks'
import { modals } from '@mantine/modals'
import { IconCheck, IconFileImport, IconInfoCircle, IconPlus, IconTrash } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  useBirimFiyatlar,
  useHakedisler,
  useKapanis,
  useHakedisOlustur,
  useProjeler,
  useSozlesme,
  useSozlesmeAktiflestir,
  useSozlesmeKalemiEkle,
  useSozlesmeKalemiSil,
} from '../api/hooks'
import type { HakedisListe, Sozlesme } from '../api/types'
import { IsDegisiklikleri } from '../components/IsDegisiklikleri'
import { KalemDosyasiModal } from '../components/KalemDosyasiModal'
import { KapanisBolumu } from '../components/KapanisBolumu'
import { SozlesmeAyarlari } from '../components/SozlesmeAyarlari'
import { BosDurum, HakedisDurumRozeti, OzetKarti, SayfaBasligi, SorguDurumu, SozlesmeDurumRozeti } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { asamaEtiketi, formatMiktar, formatOran, formatPara, formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'

export function SozlesmeDetayPage() {
  const { id = '' } = useParams()
  const sorgu = useSozlesme(id)

  return (
    <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
      {sorgu.data && <SozlesmeDetay sozlesme={sorgu.data} />}
    </SorguDurumu>
  )
}

function SozlesmeDetay({ sozlesme: s }: { sozlesme: Sozlesme }) {
  const projeler = useProjeler(1, undefined, 100)
  const aktiflestir = useSozlesmeAktiflestir(s.id)
  const proje = projeler.data?.items.find((p) => p.id === s.projeId)
  const taslak = s.durum === 'Taslak'
  const duzenleyebilir = useYetki('ManageContracts')

  const aktiflestirOnayi = () =>
    modals.openConfirmModal({
      title: 'Sözleşme aktifleştirilsin mi?',
      children: (
        <Text size="sm">
          Aktifleştirildikten sonra iş kalemleri değiştirilemez ve hakediş yapılmaya başlanabilir.
        </Text>
      ),
      labels: { confirm: 'Aktifleştir', cancel: 'Vazgeç' },
      onConfirm: () => aktiflestir.mutate(undefined, { onSuccess: () => basariBildir('Sözleşme aktifleştirildi.') }),
    })

  return (
    <>

      <SayfaBasligi
        ust={
          <Breadcrumbs separator="/" separatorMargin={6}>
            <Anchor component={Link} to="/sozlesmeler" size="sm">
              Sözleşmeler
            </Anchor>
            <Text size="sm">{s.sozlesmeNo}</Text>
          </Breadcrumbs>
        }
        baslik={
          <Group gap="sm">
            {s.sozlesmeNo} — {s.konu} <SozlesmeDurumRozeti durum={s.durum} />
          </Group>
        }
        aciklama={`${proje?.name ?? ''} • ${s.taseronUnvani}`}
        sag={
          taslak && duzenleyebilir && (
            <Button
              leftSection={<IconCheck size={16} />}
              onClick={aktiflestirOnayi}
              disabled={s.kalemler.length === 0}
              loading={aktiflestir.isPending}
            >
              Sözleşmeyi aktifleştir
            </Button>
          )
        }
      />

      <SimpleGrid cols={{ base: 2, md: 3, xl: 6 }} mb="lg">
        <Bilgi etiket="Sözleşme bedeli" deger={formatPara(s.sozlesmeBedeli)} vurgulu />
        <Bilgi etiket="Sözleşme tarihi" deger={formatTarih(s.sozlesmeTarihi)} />
        <Bilgi etiket="Hesap türü" deger={s.profil.mod === 'Kamu' ? 'Kamu yapım işi' : 'Özel taşeron'} />
        <Bilgi
          etiket="KDV / tevkifat"
          deger={`${formatOran(s.profil.kdvOrani)} / ${
            s.profil.kdvTevkifatOrani
              ? `${Math.round(s.profil.kdvTevkifatOrani * 10)}/10${s.profil.aliciTuru === 'DigerKdvMukellefi' ? ' (eşikli)' : ''}`
              : 'yok'
          }`}
        />
        <Bilgi etiket="Teminat" deger={formatOran(s.profil.teminatOrani)} />
        <Bilgi etiket="Stopaj" deger={s.profil.stopajOrani ? formatOran(s.profil.stopajOrani) : 'Yok'} />
        <Bilgi etiket="Damga vergisi" deger={s.profil.damgaVergisiOrani ? `binde ${(s.profil.damgaVergisiOrani * 1000).toLocaleString('tr-TR')}` : 'Yok'} />
        <Bilgi etiket="Avans" deger={s.profil.avansTutari ? formatPara(s.profil.avansTutari) : 'Yok'} />
        <Bilgi
          etiket="Gecikme cezası"
          deger={s.profil.gunlukGecikmeCezasiOrani ? `günlük binde ${(s.profil.gunlukGecikmeCezasiOrani * 1000).toLocaleString('tr-TR')}` : 'Yok'}
        />
      </SimpleGrid>

      <Stack gap="lg">
        <SozlesmeAyarlari sozlesme={s} />
        <KalemlerBolumu sozlesme={s} />
        {taslak ? (
          <Alert icon={<IconInfoCircle />} color="gold" radius="md">
            İş kalemlerini (poz, birim fiyat, miktar) ekledikten sonra sözleşmeyi aktifleştirin. Hakediş sadece aktif
            sözleşmelere yapılabilir.
          </Alert>
        ) : (
          <>
            <HakedislerBolumu sozlesme={s} />
            <KapanisBolumu sozlesme={s} />
            <IsDegisiklikleri sozlesme={s} />
          </>
        )}
      </Stack>
    </>
  )
}

function Bilgi({ etiket, deger, vurgulu }: { etiket: string; deger: string; vurgulu?: boolean }) {
  if (vurgulu)
    return (
      <div style={{ gridColumn: 'span 2' }}>
        <OzetKarti etiket={etiket} deger={deger} tur="hero" />
      </div>
    )
  return (
    <div className="hk-stat">
      <span className="hk-stat-label">{etiket}</span>
      <Text fw={600} size="sm" truncate title={deger}>
        {deger}
      </Text>
    </div>
  )
}

// ---------------------------------------------------------------- Kalemler

interface KalemFormu {
  pozNo: string
  tanim: string
  birim: string
  miktar: number | string
  birimFiyat: number | string
}

function KalemlerBolumu({ sozlesme: s }: { sozlesme: Sozlesme }) {
  const ekle = useSozlesmeKalemiEkle(s.id)
  const sil = useSozlesmeKalemiSil(s.id)
  const taslak = useYetki('ManageContracts') && s.durum === 'Taslak'
  const [dosyaAcik, dosya] = useDisclosure()

  const form = useForm<KalemFormu>({
    initialValues: { pozNo: '', tanim: '', birim: '', miktar: '', birimFiyat: '' },
    validate: {
      pozNo: (v) => (v.trim() ? null : 'Zorunlu'),
      tanim: (v) => (v.trim() ? null : 'Zorunlu'),
      birim: (v) => (v.trim() ? null : 'Zorunlu'),
      miktar: (v) => (Number(v) > 0 ? null : '> 0 olmalı'),
      birimFiyat: (v) => (Number(v) > 0 ? null : '> 0 olmalı'),
    },
  })

  // Öneriler sözleşme tarihinde geçerli fiyatlardan gelir; seçilen değerler elle değiştirilebilir.
  const [pozArama] = useDebouncedValue(form.values.pozNo.trim(), 250)
  const oneriler = useBirimFiyatlar(s.sozlesmeTarihi, pozArama, 1, 8, taslak && pozArama.length >= 2).data?.items ?? []
  const pozSecildi = (poz: string) => {
    const o = oneriler.find((x) => x.pozCode === poz)
    if (o) form.setValues({ pozNo: o.pozCode, tanim: o.description, birim: o.unit, birimFiyat: o.unitPrice })
  }

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <Title order={4} className="hk-section-title">
          İş kalemleri (birim fiyat cetveli)
        </Title>
        {taslak && (
          <Button variant="light" leftSection={<IconFileImport size={16} />} onClick={dosya.open}>
            Excel’den al
          </Button>
        )}
      </Group>
      {dosyaAcik && <KalemDosyasiModal sozlesmeId={s.id} onKapat={dosya.close} />}
      {s.kalemler.length ? (
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Poz no</Table.Th>
              <Table.Th>Tanım</Table.Th>
              <Table.Th>Birim</Table.Th>
              <Table.Th ta="right">Miktar</Table.Th>
              <Table.Th ta="right">Birim fiyat</Table.Th>
              <Table.Th ta="right">Tutar</Table.Th>
              {taslak && <Table.Th />}
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {s.kalemler.map((k) => (
              <Table.Tr key={k.id}>
                <Table.Td fw={600}>{k.pozNo}</Table.Td>
                <Table.Td>{k.tanim}</Table.Td>
                <Table.Td>{k.birim}</Table.Td>
                <Table.Td ta="right">
                  {formatMiktar(k.miktar)}
                  {k.miktar !== k.ilkMiktar && (
                    <Text size="xs" c="dimmed">
                      ilk: {formatMiktar(k.ilkMiktar)}
                    </Text>
                  )}
                </Table.Td>
                <Table.Td ta="right">{formatPara(k.birimFiyat)}</Table.Td>
                <Table.Td ta="right">{formatPara(k.tutar)}</Table.Td>
                {taslak && (
                  <Table.Td w={40}>
                    <Tooltip label="Kalemi sil">
                      <ActionIcon color="red" variant="subtle" onClick={() => sil.mutate(k.id)} loading={sil.isPending && sil.variables === k.id}>
                        <IconTrash size={16} />
                      </ActionIcon>
                    </Tooltip>
                  </Table.Td>
                )}
              </Table.Tr>
            ))}
          </Table.Tbody>
          <Table.Tfoot>
            <Table.Tr>
              <Table.Th colSpan={5} ta="right">
                Sözleşme bedeli (KDV hariç)
              </Table.Th>
              <Table.Th ta="right">{formatPara(s.sozlesmeBedeli)}</Table.Th>
              {taslak && <Table.Th />}
            </Table.Tr>
          </Table.Tfoot>
        </Table>
      ) : (
        <BosDurum>Henüz iş kalemi yok.</BosDurum>
      )}

      {taslak && (
        <form
          onSubmit={form.onSubmit((d) =>
            ekle.mutate(
              { pozNo: d.pozNo.trim(), tanim: d.tanim.trim(), birim: d.birim.trim(), miktar: Number(d.miktar), birimFiyat: Number(d.birimFiyat) },
              { onSuccess: () => form.reset() },
            ),
          )}
        >
          <Group align="flex-start" mt="md" gap="xs" wrap="wrap">
            <Autocomplete
              placeholder="Poz no (15.150.1005)"
              w={170}
              limit={8}
              comboboxProps={{ width: 420, position: 'bottom-start' }}
              data={oneriler.map((o) => o.pozCode)}
              filter={({ options }) => options}
              renderOption={({ option }) => {
                const o = oneriler.find((x) => x.pozCode === option.value)
                return (
                  <div>
                    <Text size="sm" fw={600}>
                      {option.value} · {formatPara(o?.unitPrice ?? 0)}
                    </Text>
                    <Text size="xs" c="dimmed">
                      {o?.description}
                    </Text>
                  </div>
                )
              }}
              onOptionSubmit={pozSecildi}
              {...form.getInputProps('pozNo')}
            />
            <TextInput placeholder="Tanım (C30 hazır beton)" style={{ flex: 1, minWidth: 200 }} {...form.getInputProps('tanim')} />
            <TextInput placeholder="Birim (m³)" w={90} {...form.getInputProps('birim')} />
            <NumberInput placeholder="Miktar" w={120} thousandSeparator="." decimalSeparator="," min={0} hideControls {...form.getInputProps('miktar')} />
            <NumberInput placeholder="Birim fiyat ₺" w={140} thousandSeparator="." decimalSeparator="," min={0} decimalScale={2} hideControls {...form.getInputProps('birimFiyat')} />
            <Button type="submit" leftSection={<IconPlus size={16} />} loading={ekle.isPending}>
              Kalem ekle
            </Button>
          </Group>
        </form>
      )}
    </Paper>
  )
}

// ---------------------------------------------------------------- Hakedişler

function HakedislerBolumu({ sozlesme: s }: { sozlesme: Sozlesme }) {
  const navigate = useNavigate()
  const acabilir = useYetki('EditPayments')
  const sorgu = useHakedisler(s.id)
  const [modalAcik, modal] = useDisclosure()
  const hakedisler = sorgu.data?.items ?? []
  const acikHakedis = hakedisler.find((h) => h.durum !== 'Onaylandi')
  const kapandi = !!hakedisler[0]?.kesin

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <Title order={4} className="hk-section-title">Hakedişler</Title>
        {acabilir && (
          <Tooltip label={acikHakedis ? 'Önceki hakediş onaylanmadan yenisi açılamaz' : 'Kesin hakediş yapıldı, sözleşme kapandı'} disabled={!acikHakedis && !kapandi}>
            <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={modal.open} disabled={!!acikHakedis || kapandi}>
              Yeni hakediş
            </Button>
          </Tooltip>
        )}
      </Group>

      <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
        {hakedisler.length ? (
          <Table highlightOnHover>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>No</Table.Th>
                <Table.Th>Dönem</Table.Th>
                <Table.Th>Durum</Table.Th>
                <Table.Th ta="right">Bu dönem iş tutarı</Table.Th>
                <Table.Th ta="right">Net ödenecek</Table.Th>
                <Table.Th>Onay tarihi</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {hakedisler.map((h) => (
                <Table.Tr key={h.id} style={{ cursor: 'pointer' }} onClick={() => navigate(`/hakedisler/${h.id}`)}>
                  <Table.Td fw={600}>
                    {h.donemNo}. {h.kesin ? 'Kesin hakediş' : 'Hakediş'}
                  </Table.Td>
                  <Table.Td>
                    {formatTarih(h.donemBaslangic)} – {formatTarih(h.donemBitis)}
                  </Table.Td>
                  <Table.Td>
                    <HakedisDurumRozeti durum={h.durum} />
                    {h.bekleyenAsama && (
                      <Text size="xs" c="dimmed">
                        {asamaEtiketi[h.bekleyenAsama]}
                      </Text>
                    )}
                  </Table.Td>
                  <Table.Td ta="right">{formatPara(h.buDonemIsTutari)}</Table.Td>
                  <Table.Td ta="right" fw={600}>
                    {formatPara(h.netOdenecekTutar)}
                  </Table.Td>
                  <Table.Td>{formatTarih(h.onaylanmaTarihi)}</Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        ) : (
          <BosDurum>Henüz hakediş yok. İlk dönemin hakedişini açarak başlayın.</BosDurum>
        )}
      </SorguDurumu>

      <Modal opened={modalAcik} onClose={modal.close} title="Yeni hakediş">
        <HakedisFormu
          sozlesme={s}
          sonHakedis={hakedisler[0]}
          onKaydedildi={(id) => {
            modal.close()
            navigate(`/hakedisler/${id}`)
          }}
        />
      </Modal>
    </Paper>
  )
}

function HakedisFormu({
  sozlesme,
  sonHakedis,
  onKaydedildi,
}: {
  sozlesme: Sozlesme
  sonHakedis?: HakedisListe
  onKaydedildi: (id: string) => void
}) {
  const olustur = useHakedisOlustur(sozlesme.id)
  const kesinAcilabilir = !!useKapanis(sozlesme.id).data?.kesinHakedisAcilabilir
  // Varsayılan dönem: önceki dönemin ertesi gününden o ayın sonuna kadar.
  const baslangic = sonHakedis ? dayjs(sonHakedis.donemBitis).add(1, 'day') : dayjs(sozlesme.sozlesmeTarihi)
  const form = useForm({
    initialValues: {
      donemBaslangic: baslangic.format('YYYY-MM-DD') as string | null,
      donemBitis: baslangic.endOf('month').format('YYYY-MM-DD') as string | null,
      kesin: false,
    },
    validate: {
      donemBaslangic: (v) => (v ? null : 'Zorunlu'),
      donemBitis: (v, d) => (!v ? 'Zorunlu' : d.donemBaslangic && v < d.donemBaslangic ? 'Bitiş başlangıçtan önce olamaz' : null),
    },
  })

  return (
    <form
      onSubmit={form.onSubmit((d) =>
        olustur.mutate(
          { donemBaslangic: d.donemBaslangic!, donemBitis: d.donemBitis!, kesin: d.kesin },
          {
            onSuccess: (id) => {
              basariBildir('Hakediş açıldı. Kümülatif miktarları girin.')
              onKaydedildi(id)
            },
          },
        ),
      )}
    >
      <Stack>
        <Text size="sm" c="dimmed">
          {sonHakedis
            ? `Önceki miktarlar ${sonHakedis.donemNo}. hakedişten (onaylı) otomatik alınır.`
            : 'Bu sözleşmenin ilk hakedişi olacak.'}
        </Text>
        <Group grow>
          <DateInput label="Dönem başlangıcı" valueFormat="DD.MM.YYYY" {...form.getInputProps('donemBaslangic')} />
          <DateInput label="Dönem bitişi" valueFormat="DD.MM.YYYY" {...form.getInputProps('donemBitis')} />
        </Group>
        <Checkbox
          label="Kesin hakediş (sözleşmenin son hakedişi)"
          description={
            kesinAcilabilir
              ? 'Onaylanınca sözleşmenin hesabı kapanır.'
              : `Önce Kapanış adımlarında ${sozlesme.profil.mod === 'Kamu' ? 'kesin hesap onayı ve kesin kabul' : 'geçici kabul'} tarihini girin.`
          }
          disabled={!kesinAcilabilir}
          {...form.getInputProps('kesin', { type: 'checkbox' })}
        />
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={olustur.isPending}>
            Hakedişi aç
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
