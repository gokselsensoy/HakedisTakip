import { ActionIcon, Alert, Button, Group, NumberInput, Paper, SimpleGrid, Stack, Table, Text, TextInput, Title, Tooltip } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { modals } from '@mantine/modals'
import { IconFileCode, IconLock, IconPlus, IconTrash } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { dosyaIndir } from '../api/client'
import { useOdemeBelgeleriKaydet, useOdemeDosyasi, useOdemeEkle, useOdemeSil } from '../api/hooks'
import type { Hakedis, OdemeBelgesi, OdemeDosyasi, Tarih } from '../api/types'
import { basariBildir, hataBildir } from '../lib/bildirim'
import { formatPara, formatTarih, odemeBelgesiEtiketi } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { BosDurum, OdemeDurumRozeti, SorguDurumu } from './Ortak'

const bugun = () => dayjs().format('YYYY-MM-DD')

/** Onaylı hakedişin vadesi, ödeme öncesi belgeleri ve yapılan ödemeler. */
export function OdemeBolumu({ hakedis: h }: { hakedis: Hakedis }) {
  const sorgu = useOdemeDosyasi(h.id)
  const [indiriliyor, setIndiriliyor] = useState(false)

  const eFaturaIndir = async () => {
    setIndiriliyor(true)
    try {
      await dosyaIndir(`/hakedisler/${h.id}/e-fatura`, `e-fatura-taslak-${h.donemNo}.xml`)
    } catch (e) {
      hataBildir(e)
    } finally {
      setIndiriliyor(false)
    }
  }

  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <Group gap="sm">
          <Title order={4} className="hk-section-title">
            Ödeme
          </Title>
          {sorgu.data && <OdemeDurumRozeti ozet={sorgu.data.ozet} />}
        </Group>
        <Tooltip label="Taşeronun keseceği faturanın UBL-TR örneği. İmzasızdır, GİB'e gönderilmez." multiline w={260}>
          <Button size="xs" variant="default" leftSection={<IconFileCode size={16} />} loading={indiriliyor} onClick={eFaturaIndir}>
            E-fatura taslağı
          </Button>
        </Tooltip>
      </Group>
      <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
        {sorgu.data && (
          // Sunucudaki veri değişince form yeniden kurulur; yalnız tazelenince kaydedilmemiş girişler kalır.
          <Icerik key={JSON.stringify(sorgu.data)} hakedisId={h.id} dosya={sorgu.data} />
        )}
      </SorguDurumu>
    </Paper>
  )
}

function Icerik({ hakedisId, dosya: d }: { hakedisId: string; dosya: OdemeDosyasi }) {
  const yetkili = useYetki('RecordPayments')
  const o = d.ozet
  return (
    <Stack>
      <SimpleGrid cols={{ base: 2, md: 4 }}>
        <Deger etiket="Ödenecek" deger={formatPara(o.odenecek)} />
        <Deger etiket="Ödenen" deger={formatPara(o.odenen)} />
        <Deger etiket="Kalan" deger={formatPara(o.kalan)} />
        <Deger etiket="Son ödeme günü" deger={formatTarih(o.sonGun)} alt={o.vadeAciklamasi} gecikti={o.gecikmeGunu > 0} />
      </SimpleGrid>
      {o.eksikBelgeler.length > 0 && (
        <Alert color="gold" icon={<IconLock />} title="Ödeme kilitli">
          Eksik veya süresi dolmuş: {o.eksikBelgeler.map((b) => odemeBelgesiEtiketi[b]).join(', ')}.
        </Alert>
      )}
      <SimpleGrid cols={{ base: 1, lg: 2 }} spacing="xl">
        <Belgeler hakedisId={hakedisId} dosya={d} yetkili={yetkili} />
        <Odemeler hakedisId={hakedisId} dosya={d} yetkili={yetkili} />
      </SimpleGrid>
    </Stack>
  )
}

function Deger({ etiket, deger, alt, gecikti }: { etiket: string; deger: string; alt?: string; gecikti?: boolean }) {
  return (
    <div>
      <Text size="xs" c="dimmed">
        {etiket}
      </Text>
      <Text fw={600} c={gecikti ? 'red' : undefined}>
        {deger}
      </Text>
      {alt && (
        <Text size="xs" c="dimmed">
          {alt}
        </Text>
      )}
    </div>
  )
}

function Belgeler({ hakedisId, dosya: d, yetkili }: { hakedisId: string; dosya: OdemeDosyasi; yetkili: boolean }) {
  const kaydet = useOdemeBelgeleriKaydet(hakedisId)
  const [faturaNo, setFaturaNo] = useState(d.faturaNo ?? '')
  const [faturaTarihi, setFaturaTarihi] = useState<Tarih | null>(d.faturaTarihi)
  const [tahakkuk, setTahakkuk] = useState<Tarih | null>(d.tahakkukTarihi)
  const belgeler = d.belgeler.filter((b) => b.belge !== 'Fatura')
  const [tarihler, setTarihler] = useState<Partial<Record<OdemeBelgesi, Tarih | null>>>(() =>
    Object.fromEntries(belgeler.map((b) => [b.belge, b.tarih])),
  )
  const tarihAyari = { valueFormat: 'DD.MM.YYYY', clearable: true, maxDate: bugun(), disabled: !yetkili } as const

  return (
    <form
      onSubmit={(e) => {
        e.preventDefault()
        kaydet.mutate(
          {
            faturaNo: faturaNo.trim() || null,
            faturaTarihi,
            tahakkukTarihi: tahakkuk,
            belgeler: belgeler.flatMap(({ belge }) => (tarihler[belge] ? [{ belge, tarih: tarihler[belge]! }] : [])),
          },
          { onSuccess: () => basariBildir('Ödeme belgeleri kaydedildi.') },
        )
      }}
    >
      <Text fw={600} size="sm" mb="xs">
        Belgeler
      </Text>
      <Stack gap="xs">
        <Group grow align="flex-start">
          <TextInput label="Fatura no" maxLength={30} disabled={!yetkili} value={faturaNo} onChange={(e) => setFaturaNo(e.currentTarget.value)} />
          <DateInput label="Fatura tarihi" {...tarihAyari} value={faturaTarihi} onChange={setFaturaTarihi} />
        </Group>
        {d.mod === 'Kamu' && <DateInput label="Tahakkuk tarihi" {...tarihAyari} value={tahakkuk} onChange={setTahakkuk} />}
        {belgeler.map((b) => (
          <DateInput
            key={b.belge}
            label={`${odemeBelgesiEtiketi[b.belge]} (belge tarihi)`}
            error={b.suresiGecti && tarihler[b.belge] === b.tarih ? 'Süresi doldu (15 gün), yenisi gerekli' : undefined}
            {...tarihAyari}
            value={tarihler[b.belge] ?? null}
            onChange={(t) => setTarihler((x) => ({ ...x, [b.belge]: t }))}
          />
        ))}
        {yetkili && (
          <Group justify="flex-end">
            <Button type="submit" variant="default" loading={kaydet.isPending}>
              Belgeleri kaydet
            </Button>
          </Group>
        )}
      </Stack>
    </form>
  )
}

function Odemeler({ hakedisId, dosya: d, yetkili }: { hakedisId: string; dosya: OdemeDosyasi; yetkili: boolean }) {
  const ekle = useOdemeEkle(hakedisId)
  const sil = useOdemeSil(hakedisId)
  const [tarih, setTarih] = useState<Tarih | null>(bugun())
  const [tutar, setTutar] = useState<number | string>(d.ozet.kalan)
  const [aciklama, setAciklama] = useState('')

  const silOnayi = (id: string, metin: string) =>
    modals.openConfirmModal({
      title: 'Ödeme kaydı silinsin mi?',
      children: <Text size="sm">{metin} tutarındaki kayıt silinir. İşlem kaydında iz kalır.</Text>,
      labels: { confirm: 'Sil', cancel: 'Vazgeç' },
      confirmProps: { color: 'red' },
      onConfirm: () => sil.mutate(id, { onSuccess: () => basariBildir('Ödeme kaydı silindi.') }),
    })

  return (
    <div>
      <Text fw={600} size="sm" mb="xs">
        Yapılan ödemeler
      </Text>
      {d.odemeler.length ? (
        <Table>
          <Table.Tbody>
            {d.odemeler.map((x) => (
              <Table.Tr key={x.id}>
                <Table.Td>{formatTarih(x.tarih)}</Table.Td>
                <Table.Td>{x.aciklama ?? '—'}</Table.Td>
                <Table.Td ta="right" fw={600}>
                  {formatPara(x.tutar)}
                </Table.Td>
                {yetkili && (
                  <Table.Td w={40}>
                    <ActionIcon variant="subtle" color="red" aria-label="Ödeme kaydını sil" onClick={() => silOnayi(x.id, formatPara(x.tutar))}>
                      <IconTrash size={16} />
                    </ActionIcon>
                  </Table.Td>
                )}
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      ) : (
        <BosDurum>Henüz ödeme kaydı yok.</BosDurum>
      )}
      {yetkili && d.ozet.kalan > 0 && d.ozet.eksikBelgeler.length === 0 && (
        <form
          onSubmit={(e) => {
            e.preventDefault()
            if (tarih && Number(tutar) > 0)
              ekle.mutate({ tarih, tutar: Number(tutar), aciklama: aciklama.trim() || null }, { onSuccess: () => basariBildir('Ödeme kaydedildi.') })
          }}
        >
          <Stack gap="xs" mt="md">
            <Group grow>
              <DateInput label="Ödeme tarihi" valueFormat="DD.MM.YYYY" maxDate={bugun()} value={tarih} onChange={setTarih} />
              <NumberInput
                label="Tutar"
                min={0.01}
                max={d.ozet.kalan}
                decimalScale={2}
                decimalSeparator=","
                thousandSeparator="."
                hideControls
                suffix=" ₺"
                value={tutar}
                onChange={setTutar}
              />
            </Group>
            <TextInput label="Açıklama" maxLength={500} value={aciklama} onChange={(e) => setAciklama(e.currentTarget.value)} />
            <Group justify="space-between">
              <Text size="xs" c="dimmed">
                Yapılmış ödemeyi kaydeder, para göndermez.
              </Text>
              <Button type="submit" variant="gold" leftSection={<IconPlus size={16} />} disabled={!tarih || !(Number(tutar) > 0)} loading={ekle.isPending}>
                Ödemeyi kaydet
              </Button>
            </Group>
          </Stack>
        </form>
      )}
    </div>
  )
}
