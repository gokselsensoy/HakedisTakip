import { ActionIcon, Alert, Button, Checkbox, Group, Modal, NumberInput, Paper, Select, SimpleGrid, Stack, Table, Text, TextInput, Title } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { modals } from '@mantine/modals'
import { IconArrowBackUp, IconLock, IconPencil, IconTrash } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useKabulTarihleriKaydet, useKapanis, useOdemeKosullariKaydet, useTeminatIadesiEkle, useTeminatIadesiSil } from '../api/hooks'
import type { KabulTarihleri, Kapanis, OdemeBelgesi, Sozlesme, Tarih, TeminatTuru } from '../api/types'
import { basariBildir } from '../lib/bildirim'
import { formatOran, formatPara, formatTarih, odemeBelgesiEtiketi, teminatTuruEtiketi } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { SorguDurumu } from './Ortak'

const bugun = () => dayjs().format('YYYY-MM-DD')
const adimlar: { alan: keyof KabulTarihleri; etiket: string; aciklama: string }[] = [
  { alan: 'geciciKabul', etiket: 'Geçici kabul', aciklama: 'İş bitti, eksikleri tespit edildi' },
  { alan: 'kesinHesapOnay', etiket: 'Kesin hesap onayı', aciklama: 'Son metraj ve hesap onaylandı' },
  { alan: 'sgkIlisiksizlik', etiket: 'SGK ilişiksizlik belgesi', aciklama: 'Belgenin tarihi' },
  { alan: 'kesinKabul', etiket: 'Kesin kabul', aciklama: 'Teminat süresi sonunda yapılan kabul' },
]

/** Sözleşmenin kapanışı: ödeme koşulları, kabul tarihleri, teminat bakiyesi ve iadeleri. */
export function KapanisBolumu({ sozlesme: s }: { sozlesme: Sozlesme }) {
  const sorgu = useKapanis(s.id)
  return (
    <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
      {sorgu.data && <Icerik sozlesme={s} kapanis={sorgu.data} />}
    </SorguDurumu>
  )
}

function Icerik({ sozlesme: s, kapanis: k }: { sozlesme: Sozlesme; kapanis: Kapanis }) {
  const sozlesmeYetkisi = useYetki('ManageContracts')
  const odemeYetkisi = useYetki('RecordPayments')
  const [acik, setAcik] = useState<'kosul' | 'kabul' | 'iade' | null>(null)
  const kapat = () => setAcik(null)
  const iadeSil = useTeminatIadesiSil(s.id)
  const iadeEdilebilir = k.teminatlar.reduce((t, x) => t + x.iadeEdilebilir, 0)

  const silOnayi = (id: string, tutar: number) =>
    modals.openConfirmModal({
      title: 'Teminat iadesi silinsin mi?',
      children: <Text size="sm">{formatPara(tutar)} tutarındaki iade kaydı silinir ve teminat bakiyesine geri eklenir.</Text>,
      labels: { confirm: 'Sil', cancel: 'Vazgeç' },
      confirmProps: { color: 'red' },
      onConfirm: () => iadeSil.mutate(id, { onSuccess: () => basariBildir('Teminat iadesi silindi.') }),
    })

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <Title order={4} className="hk-section-title">
          Ödeme koşulları ve kapanış
        </Title>
        {s.durum === 'Aktif' && odemeYetkisi && (
          <Button variant="gold" leftSection={<IconArrowBackUp size={16} />} disabled={iadeEdilebilir <= 0} onClick={() => setAcik('iade')}>
            Teminat iade et
          </Button>
        )}
      </Group>
      {k.kapandi && (
        <Alert color="olive" icon={<IconLock />} mb="md">
          Kesin hakediş onaylandı. Bu sözleşmede yeni hakediş açılamaz ve miktarlar değiştirilemez.
        </Alert>
      )}
      <SimpleGrid cols={{ base: 1, lg: 2 }} spacing="xl">
        <div>
          <Baslik metin="Ödeme koşulları" onDuzenle={sozlesmeYetkisi ? () => setAcik('kosul') : undefined} />
          <Text size="sm">
            Vade: {s.profil.mod === 'Kamu' ? 'tahakkuktan' : 'faturadan'} sonra {k.odemeKosullari.vadeGun} gün
          </Text>
          <Text size="sm">Aranan belgeler: {k.odemeKosullari.belgeler.map((b) => odemeBelgesiEtiketi[b]).join(', ') || 'yok'}</Text>
          <Text size="sm">Geçici kabulde teminat iadesi: {formatOran(k.odemeKosullari.geciciKabulIadeOrani)}</Text>
        </div>
        {s.durum === 'Aktif' && (
          <div>
            <Baslik metin="Kapanış adımları" onDuzenle={sozlesmeYetkisi ? () => setAcik('kabul') : undefined} />
            {adimlar.map((a) => (
              <Group key={a.alan} justify="space-between" gap="xs">
                <Text size="sm" c={k.kabulTarihleri[a.alan] ? undefined : 'dimmed'}>
                  {a.etiket}
                </Text>
                <Text size="sm">{k.kabulTarihleri[a.alan] ? formatTarih(k.kabulTarihleri[a.alan]) : 'Bekliyor'}</Text>
              </Group>
            ))}
          </div>
        )}
      </SimpleGrid>

      {k.teminatlar.length > 0 && (
        <Table.ScrollContainer minWidth={640} mt="lg">
          <Table>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Teminat</Table.Th>
                <Table.Th ta="right">Kesilen</Table.Th>
                <Table.Th ta="right">İade edilen</Table.Th>
                <Table.Th ta="right">Bakiye</Table.Th>
                <Table.Th ta="right">Şu an iade edilebilir</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {k.teminatlar.map((t) => (
                <Table.Tr key={t.tur}>
                  <Table.Td>
                    {teminatTuruEtiketi[t.tur]}
                    {t.bekleyen && (
                      <Text size="xs" c="dimmed">
                        {t.bekleyen}
                      </Text>
                    )}
                  </Table.Td>
                  <Table.Td ta="right">{formatPara(t.kesilen)}</Table.Td>
                  <Table.Td ta="right">{formatPara(t.iadeEdilen)}</Table.Td>
                  <Table.Td ta="right">{formatPara(t.bakiye)}</Table.Td>
                  <Table.Td ta="right" fw={600}>
                    {formatPara(t.iadeEdilebilir)}
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      )}
      {k.iadeler.map((i) => (
        <Group key={i.id} gap="sm" mt="xs">
          <Text size="sm">
            {i.no}. iade — {formatTarih(i.tarih)}: <b>{formatPara(i.tutar)}</b> ({teminatTuruEtiketi[i.tur].toLocaleLowerCase('tr')}){i.aciklama && ` · ${i.aciklama}`}
          </Text>
          {odemeYetkisi && (
            <ActionIcon variant="subtle" color="red" aria-label={`${i.no}. iadeyi sil`} onClick={() => silOnayi(i.id, i.tutar)}>
              <IconTrash size={16} />
            </ActionIcon>
          )}
        </Group>
      ))}

      {acik === 'kosul' && <KosulModali sozlesme={s} kapanis={k} onKapat={kapat} />}
      {acik === 'kabul' && <KabulModali sozlesme={s} kapanis={k} onKapat={kapat} />}
      {acik === 'iade' && <IadeModali sozlesme={s} kapanis={k} onKapat={kapat} />}
    </Paper>
  )
}

function Baslik({ metin, onDuzenle }: { metin: string; onDuzenle?: () => void }) {
  return (
    <Group justify="space-between" mb={4}>
      <Text fw={600} size="sm">
        {metin}
      </Text>
      {onDuzenle && (
        <ActionIcon variant="subtle" aria-label={`${metin}: düzenle`} onClick={onDuzenle}>
          <IconPencil size={16} />
        </ActionIcon>
      )}
    </Group>
  )
}

interface ModalOzellikleri {
  sozlesme: Sozlesme
  kapanis: Kapanis
  onKapat: () => void
}

function KosulModali({ sozlesme: s, kapanis: k, onKapat }: ModalOzellikleri) {
  const kaydet = useOdemeKosullariKaydet(s.id)
  const [vade, setVade] = useState<number | string>(k.odemeKosullari.vadeGun)
  const [oran, setOran] = useState<number | string>(k.odemeKosullari.geciciKabulIadeOrani * 100)
  const [belgeler, setBelgeler] = useState<string[]>(k.odemeKosullari.belgeler)
  const kamu = s.profil.mod === 'Kamu'
  return (
    <Modal opened onClose={onKapat} title="Ödeme koşulları">
      <Stack>
        <NumberInput
          label={kamu ? 'Vade (tahakkuktan sonra gün)' : 'Vade (faturadan sonra gün)'}
          min={1}
          max={365}
          allowDecimal={false}
          value={vade}
          onChange={setVade}
        />
        {!kamu && Number(vade) > 60 && (
          <Alert color="gold">
            60 günü aşan vade ancak açıkça kararlaştırılmışsa ve alacaklının aleyhine ağır haksızlık yaratmıyorsa geçerlidir; alacaklı KOBİ ise 60 gün
            aşılamaz (TTK md. 1530).
          </Alert>
        )}
        <NumberInput label="Geçici kabulde iade edilecek teminat (%)" min={0} max={100} decimalScale={2} decimalSeparator="," value={oran} onChange={setOran} />
        <Checkbox.Group value={belgeler} onChange={setBelgeler} label="Ödeme için aranan belgeler" description="Biri eksikse ödeme kaydedilemez.">
          <Stack gap="xs" mt="sm">
            {(Object.keys(odemeBelgesiEtiketi) as OdemeBelgesi[]).map((b) => (
              <Checkbox key={b} value={b} label={odemeBelgesiEtiketi[b]} />
            ))}
          </Stack>
        </Checkbox.Group>
        <Group justify="flex-end">
          <Button
            variant="gold"
            disabled={!Number(vade) || oran === ''}
            loading={kaydet.isPending}
            onClick={() =>
              kaydet.mutate(
                { vadeGun: Number(vade), geciciKabulIadeOrani: Math.round(Number(oran) * 100) / 10000, belgeler: belgeler as OdemeBelgesi[] },
                {
                  onSuccess: () => {
                    basariBildir('Ödeme koşulları kaydedildi.')
                    onKapat()
                  },
                },
              )
            }
          >
            Kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}

function KabulModali({ sozlesme: s, kapanis: k, onKapat }: ModalOzellikleri) {
  const kaydet = useKabulTarihleriKaydet(s.id)
  const [tarihler, setTarihler] = useState(k.kabulTarihleri)
  return (
    <Modal opened onClose={onKapat} title="Kapanış adımları">
      <Stack>
        <Text size="sm" c="dimmed">
          Kesin hakediş için {s.profil.mod === 'Kamu' ? 'kesin hesap onayı ve kesin kabul' : 'geçici kabul'} gerekir. Teminat, girilen tarihlere göre iadeye açılır.
        </Text>
        {adimlar.map((a) => (
          <DateInput
            key={a.alan}
            label={a.etiket}
            description={a.aciklama}
            valueFormat="DD.MM.YYYY"
            clearable
            maxDate={bugun()}
            value={tarihler[a.alan]}
            onChange={(t) => setTarihler((x) => ({ ...x, [a.alan]: t }))}
          />
        ))}
        <Group justify="flex-end">
          <Button
            variant="gold"
            loading={kaydet.isPending}
            onClick={() =>
              kaydet.mutate(tarihler, {
                onSuccess: () => {
                  basariBildir('Kapanış adımları kaydedildi.')
                  onKapat()
                },
              })
            }
          >
            Kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}

function IadeModali({ sozlesme: s, kapanis: k, onKapat }: ModalOzellikleri) {
  const ekle = useTeminatIadesiEkle(s.id)
  const acikTeminatlar = k.teminatlar.filter((t) => t.iadeEdilebilir > 0)
  const [tur, setTur] = useState<TeminatTuru>(acikTeminatlar[0].tur)
  const sinir = (t: TeminatTuru) => acikTeminatlar.find((x) => x.tur === t)?.iadeEdilebilir ?? 0
  const [tutar, setTutar] = useState<number | string>(sinir(tur))
  const [tarih, setTarih] = useState<Tarih | null>(bugun())
  const [aciklama, setAciklama] = useState('')
  return (
    <Modal opened onClose={onKapat} title="Teminat iadesi">
      <Stack>
        <Select
          label="Teminat"
          allowDeselect={false}
          data={acikTeminatlar.map((t) => ({ value: t.tur, label: teminatTuruEtiketi[t.tur] }))}
          value={tur}
          onChange={(v) => {
            setTur(v as TeminatTuru)
            setTutar(sinir(v as TeminatTuru))
          }}
        />
        <NumberInput
          label="Tutar"
          description={`En fazla ${formatPara(sinir(tur))}`}
          min={0.01}
          max={sinir(tur)}
          decimalScale={2}
          decimalSeparator=","
          thousandSeparator="."
          hideControls
          suffix=" ₺"
          value={tutar}
          onChange={setTutar}
        />
        <DateInput label="İade tarihi" valueFormat="DD.MM.YYYY" maxDate={bugun()} value={tarih} onChange={setTarih} />
        <TextInput label="Açıklama" maxLength={500} value={aciklama} onChange={(e) => setAciklama(e.currentTarget.value)} />
        <Text size="xs" c="dimmed">
          Yapılmış iadeyi kaydeder, para göndermez.
        </Text>
        <Group justify="flex-end">
          <Button
            variant="gold"
            disabled={!tarih || !(Number(tutar) > 0)}
            loading={ekle.isPending}
            onClick={() =>
              ekle.mutate(
                { tur, tutar: Number(tutar), tarih: tarih!, aciklama: aciklama.trim() || null },
                {
                  onSuccess: () => {
                    basariBildir('Teminat iadesi kaydedildi.')
                    onKapat()
                  },
                },
              )
            }
          >
            İadeyi kaydet
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
