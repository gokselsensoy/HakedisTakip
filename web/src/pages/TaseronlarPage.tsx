import { ActionIcon, Button, Group, Modal, Pagination, Paper, Stack, Table, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useDebouncedValue, useDisclosure } from '@mantine/hooks'
import { IconPencil, IconPlus, IconSearch } from '@tabler/icons-react'
import { useState } from 'react'
import { useTaseronGuncelle, useTaseronlar, useTaseronOlustur, type TaseronGuncelleme, type YeniTaseron } from '../api/hooks'
import type { Taseron } from '../api/types'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { useYetki } from '../lib/oturum'

export function TaseronlarPage() {
  const duzenleyebilir = useYetki('ManageContracts')
  const [sayfa, setSayfa] = useState(1)
  const [arama, setArama] = useState('')
  const [aramaGecikmeli] = useDebouncedValue(arama, 300)
  const sorgu = useTaseronlar(sayfa, aramaGecikmeli)
  const [modalAcik, modal] = useDisclosure()
  const [duzenlenen, setDuzenlenen] = useState<Taseron | null>(null)

  return (
    <>
      <SayfaBasligi
        baslik="Taşeronlar"
        aciklama="İşi alt yüklenici olarak yapan firmalar"
        sag={
          duzenleyebilir && (
            <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={modal.open}>
              Yeni taşeron
            </Button>
          )
        }
      />

      <Paper withBorder p="md">
        <TextInput
          placeholder="Unvan veya vergi no ile ara"
          leftSection={<IconSearch size={16} />}
          value={arama}
          onChange={(e) => {
            setArama(e.currentTarget.value)
            setSayfa(1)
          }}
          mb="md"
          maw={320}
        />
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.items.length ? (
            <Table highlightOnHover>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Unvan</Table.Th>
                  <Table.Th>Vergi no</Table.Th>
                  <Table.Th>Yetkili</Table.Th>
                  <Table.Th>Telefon</Table.Th>
                  <Table.Th>E-posta</Table.Th>
                  <Table.Th w={40} />
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {sorgu.data.items.map((t) => (
                  <Table.Tr key={t.id}>
                    <Table.Td fw={600}>{t.unvan}</Table.Td>
                    <Table.Td>{t.vergiNo}</Table.Td>
                    <Table.Td>{t.yetkiliKisi ?? '—'}</Table.Td>
                    <Table.Td>{t.telefon ?? '—'}</Table.Td>
                    <Table.Td>{t.eposta ?? '—'}</Table.Td>
                    <Table.Td>
                      {duzenleyebilir && (
                        <ActionIcon variant="subtle" aria-label={`${t.unvan}: düzenle`} onClick={() => setDuzenlenen(t)}>
                          <IconPencil size={16} />
                        </ActionIcon>
                      )}
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          ) : (
            <BosDurum>Henüz taşeron yok.</BosDurum>
          )}
          {(sorgu.data?.totalPages ?? 0) > 1 && (
            <Group justify="center" mt="md">
              <Pagination value={sayfa} onChange={setSayfa} total={sorgu.data!.totalPages} />
            </Group>
          )}
        </SorguDurumu>
      </Paper>

      <Modal opened={modalAcik} onClose={modal.close} title="Yeni taşeron">
        <TaseronFormu onKaydedildi={modal.close} />
      </Modal>
      {duzenlenen && (
        <Modal opened onClose={() => setDuzenlenen(null)} title="Taşeron bilgileri">
          <TaseronDuzenlemeFormu taseron={duzenlenen} onKaydedildi={() => setDuzenlenen(null)} />
        </Modal>
      )}
    </>
  )
}

/** Vergi no kaydın kimliğidir, değişmez. Adres bilgileri yalnız e-fatura taslağında kullanılır. */
function TaseronDuzenlemeFormu({ taseron: t, onKaydedildi }: { taseron: Taseron; onKaydedildi: () => void }) {
  const guncelle = useTaseronGuncelle(t.id)
  const form = useForm({
    initialValues: {
      unvan: t.unvan,
      yetkiliKisi: t.yetkiliKisi ?? '',
      telefon: t.telefon ?? '',
      eposta: t.eposta ?? '',
      vergiDairesi: t.vergiDairesi ?? '',
      adres: t.adres ?? '',
      ilce: t.ilce ?? '',
      il: t.il ?? '',
    },
    validate: {
      unvan: (v) => (v.trim() ? null : 'Unvan zorunludur'),
      eposta: (v) => (!v || /^\S+@\S+\.\S+$/.test(v) ? null : 'Geçerli bir e-posta girin'),
    },
  })
  return (
    <form
      onSubmit={form.onSubmit((d) =>
        guncelle.mutate(Object.fromEntries(Object.entries(d).map(([k, v]) => [k, bosIseNull(v)])) as unknown as TaseronGuncelleme, {
          onSuccess: () => {
            basariBildir('Taşeron bilgileri kaydedildi.')
            onKaydedildi()
          },
        }),
      )}
    >
      <Stack>
        <TextInput label="Unvan" withAsterisk {...form.getInputProps('unvan')} />
        <TextInput label="Vergi no / TCKN" value={t.vergiNo} disabled />
        <TextInput label="Yetkili kişi" {...form.getInputProps('yetkiliKisi')} />
        <Group grow>
          <TextInput label="Telefon" {...form.getInputProps('telefon')} />
          <TextInput label="E-posta" {...form.getInputProps('eposta')} />
        </Group>
        <TextInput label="Vergi dairesi" description="Bu ve aşağıdaki bilgiler e-fatura taslağı için gerekir" {...form.getInputProps('vergiDairesi')} />
        <TextInput label="Adres" {...form.getInputProps('adres')} />
        <Group grow>
          <TextInput label="İlçe" {...form.getInputProps('ilce')} />
          <TextInput label="İl" {...form.getInputProps('il')} />
        </Group>
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={guncelle.isPending}>
            Kaydet
          </Button>
        </Group>
      </Stack>
    </form>
  )
}

const bosIseNull = (v: string | null) => (v?.trim() ? v.trim() : null)

function TaseronFormu({ onKaydedildi }: { onKaydedildi: () => void }) {
  const olustur = useTaseronOlustur()
  const form = useForm<YeniTaseron>({
    initialValues: { unvan: '', vergiNo: '', yetkiliKisi: '', telefon: '', eposta: '' },
    validate: {
      unvan: (v) => (v.trim() ? null : 'Unvan zorunludur'),
      vergiNo: (v) => (/^(\d{10}|\d{11})$/.test(v) ? null : 'Vergi no 10, TCKN 11 haneli olmalıdır'),
      eposta: (v) => (!v || /^\S+@\S+\.\S+$/.test(v) ? null : 'Geçerli bir e-posta girin'),
    },
  })

  return (
    <form
      onSubmit={form.onSubmit((d) =>
        olustur.mutate(
          {
            unvan: d.unvan.trim(),
            vergiNo: d.vergiNo,
            yetkiliKisi: bosIseNull(d.yetkiliKisi),
            telefon: bosIseNull(d.telefon),
            eposta: bosIseNull(d.eposta),
          },
          {
            onSuccess: () => {
              basariBildir('Taşeron oluşturuldu.')
              onKaydedildi()
            },
          },
        ),
      )}
    >
      <Stack>
        <TextInput label="Unvan" placeholder="Yıldız Kaba İnşaat Ltd. Şti." withAsterisk {...form.getInputProps('unvan')} />
        <TextInput label="Vergi no / TCKN" placeholder="10 veya 11 hane" withAsterisk {...form.getInputProps('vergiNo')} />
        <TextInput label="Yetkili kişi" {...form.getInputProps('yetkiliKisi')} />
        <Group grow>
          <TextInput label="Telefon" {...form.getInputProps('telefon')} />
          <TextInput label="E-posta" {...form.getInputProps('eposta')} />
        </Group>
        <Group justify="flex-end">
          <Button type="submit" variant="gold" loading={olustur.isPending}>
            Kaydet
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
