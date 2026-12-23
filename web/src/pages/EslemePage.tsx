import { ActionIcon, Alert, Button, Checkbox, Group, NumberInput, Paper, Select, SimpleGrid, Stack, Table, Tabs, Text, TextInput } from '@mantine/core'
import { IconPlus, IconTrash, IconWand } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useBaslangicKurallari, useEslemeKurallari, useKuralEkle, useKuralSil, useOlcuKurallari, useOlcuKurallariKaydet } from '../api/takeoff'
import type { EslemeKurali, OlcuKurallari, OlcuTemeli } from '../api/types'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { PozGirisi } from '../components/TipEslemeModal'
import { basariBildir } from '../lib/bildirim'
import { formatMiktar } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { olcuTemeliEtiketi, olcuTemelleri, sinifAdi, siniflar } from '../lib/takeoff'

const betonSiniflari = ['C16/20', 'C20/25', 'C25/30', 'C30/37', 'C35/45', 'C40/50', 'C45/55', 'C50/60']

export function EslemePage() {
  const [parametreler, setParametreler] = useSearchParams()
  return (
    <>
      <SayfaBasligi ust={<Link to="/modeller">Modeller</Link>} baslik="Eşleme ve ölçü kuralları" aciklama="Model elemanlarının hangi poza, hangi ölçüyle gireceği" />
      <Tabs value={parametreler.get('sekme') ?? 'esleme'} onChange={(s) => setParametreler(s && s !== 'esleme' ? { sekme: s } : {}, { replace: true })}>
        <Tabs.List mb="md">
          <Tabs.Tab value="esleme">Poz eşleme</Tabs.Tab>
          <Tabs.Tab value="olcu">Ölçü kuralları</Tabs.Tab>
        </Tabs.List>
        <Tabs.Panel value="esleme">
          <PozEsleme />
        </Tabs.Panel>
        <Tabs.Panel value="olcu">
          <Olcu />
        </Tabs.Panel>
      </Tabs>
    </>
  )
}

const kosulMetni = (k: EslemeKurali) =>
  [
    k.ifcClass && sinifAdi(k.ifcClass),
    k.typeName !== null && `tip: ${k.typeName || 'tipsiz'}`,
    k.predefinedType && `tür: ${k.predefinedType}`,
    k.concreteClass,
    k.materialContains && `malzemesinde “${k.materialContains}” geçen`,
  ]
    .filter(Boolean)
    .join(', ') || 'Beton sınıfı bilinen her eleman'

function PozEsleme() {
  const sorgu = useEslemeKurallari()
  const baslangic = useBaslangicKurallari()
  const sil = useKuralSil()
  const duzenleyebilir = useYetki('ManageContracts')
  return (
    <Stack>
      <Paper withBorder p="md">
        <Group justify="space-between" align="flex-start" mb="sm">
          <Text size="sm" c="dimmed" maw={720}>
            Öncelik sırası: tipe verilen eşleme, modeldeki sınıflandırma kodu, genel kurallar. Aynı ölçü için birden çok genel kural uyarsa en çok koşulu olan kazanır. Tip eşlemeleri metraj ekranındaki “Poz bağla”
            ile eklenir.
          </Text>
          {duzenleyebilir && (
            <Button
              variant="light"
              leftSection={<IconWand size={16} />}
              loading={baslangic.isPending}
              onClick={() => baslangic.mutate(undefined, { onSuccess: (n) => basariBildir(n ? `${n} kural eklendi.` : 'Başlangıç kurallarının hepsi zaten var.') })}
            >
              Başlangıç kurallarını ekle
            </Button>
          )}
        </Group>
        {duzenleyebilir && <KuralFormu />}
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.length ? (
            <Table.ScrollContainer minWidth={600}>
              <Table>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Elemanlar</Table.Th>
                    <Table.Th>Poz</Table.Th>
                    <Table.Th>Ölçü</Table.Th>
                    <Table.Th ta="right">Çarpan</Table.Th>
                    {duzenleyebilir && <Table.Th w={40} />}
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {sorgu.data.map((k) => (
                    <Table.Tr key={k.id}>
                      <Table.Td>{kosulMetni(k)}</Table.Td>
                      <Table.Td fw={600}>{k.pozCode ?? 'Metraja girmez'}</Table.Td>
                      <Table.Td>{k.pozCode && olcuTemeliEtiketi[k.basis]}</Table.Td>
                      <Table.Td ta="right">{k.pozCode && formatMiktar(k.factor)}</Table.Td>
                      {duzenleyebilir && (
                        <Table.Td>
                          <ActionIcon color="red" variant="subtle" aria-label="Kuralı sil" loading={sil.isPending && sil.variables === k.id} onClick={() => sil.mutate(k.id)}>
                            <IconTrash size={16} />
                          </ActionIcon>
                        </Table.Td>
                      )}
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          ) : (
            <BosDurum>Henüz kural yok. Başlangıç kuralları beton, kalıp, donatı ve duvar pozlarını bağlar.</BosDurum>
          )}
        </SorguDurumu>
      </Paper>
    </Stack>
  )
}

function KuralFormu() {
  const ekle = useKuralEkle()
  const [sinif, setSinif] = useState<string | null>(null)
  const [beton, setBeton] = useState<string | null>(null)
  const [malzeme, setMalzeme] = useState('')
  const [poz, setPoz] = useState('')
  const [olcu, setOlcu] = useState<OlcuTemeli>('Volume')
  const kosulsuzOlur = olcu === 'FormworkArea' || olcu === 'RebarWeight'
  return (
    <form
      onSubmit={(e) => {
        e.preventDefault()
        ekle.mutate(
          { ifcClass: sinif, predefinedType: null, concreteClass: beton, materialContains: malzeme.trim() || null, pozCode: poz.trim(), basis: olcu, factor: 1 },
          {
            onSuccess: () => {
              setPoz('')
              basariBildir('Kural eklendi.')
            },
          },
        )
      }}
    >
      <Group align="flex-end" gap="xs" mb="md">
        <Select label="Sınıf" placeholder="Hepsi" clearable searchable w={170} comboboxProps={{ width: 280, position: 'bottom-start' }} data={siniflar} value={sinif} onChange={setSinif} />
        <Select label="Beton sınıfı" placeholder="Hepsi" clearable w={120} data={betonSiniflari} value={beton} onChange={setBeton} />
        <TextInput label="Malzemede geçen" placeholder="gazbeton" w={150} maxLength={100} value={malzeme} onChange={(e) => setMalzeme(e.currentTarget.value)} />
        <PozGirisi deger={poz} onDegis={setPoz} tarih={dayjs().format('YYYY-MM-DD')} />
        <Select label="Ölçü" w={190} allowDeselect={false} data={olcuTemelleri} value={olcu} onChange={(v) => v && setOlcu(v as OlcuTemeli)} />
        <Button type="submit" variant="light" leftSection={<IconPlus size={16} />} disabled={!poz.trim() || (!kosulsuzOlur && !sinif && !beton && !malzeme.trim())} loading={ekle.isPending}>
          Ekle
        </Button>
      </Group>
    </form>
  )
}

function Olcu() {
  const sorgu = useOlcuKurallari()
  return (
    <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
      {sorgu.data && <OlcuFormu baslangic={sorgu.data} />}
    </SorguDurumu>
  )
}

const donatiAlanlari: [keyof OlcuKurallari['rebar'], string][] = [
  ['footing', 'Temel'],
  ['column', 'Kolon'],
  ['beam', 'Kiriş'],
  ['slab', 'Döşeme'],
  ['wall', 'Perde'],
  ['other', 'Diğer'],
]

function OlcuFormu({ baslangic }: { baslangic: OlcuKurallari }) {
  const [k, setK] = useState(baslangic)
  const kaydet = useOlcuKurallariKaydet()
  const duzenleyebilir = useYetki('ManageContracts')
  const degistir = (d: Partial<OlcuKurallari>) => setK((o) => ({ ...o, ...d }))
  return (
    <Paper withBorder p="md" component="form" onSubmit={(e: React.FormEvent) => { e.preventDefault(); kaydet.mutate(k, { onSuccess: () => basariBildir('Ölçü kuralları kaydedildi.') }) }}>
      <Stack maw={760}>
        {!k.isVerified && (
          <Alert color="gold">
            Boşluk düşme ve kalıp teması için resmi metin bulunamadı, donatı oranları yalnız örnektir. Poz tariflerinizle karşılaştırıp düzeltin, sonra doğrulandı olarak işaretleyin.
          </Alert>
        )}
        <fieldset disabled={!duzenleyebilir} style={{ border: 0, padding: 0, margin: 0 }}>
          <Stack>
            <TextInput label="Ad" maxLength={200} value={k.name} onChange={(e) => degistir({ name: e.currentTarget.value })} />
            <SimpleGrid cols={{ base: 1, sm: 2 }}>
              <NumberInput
                label="Düşülmeyecek en büyük boşluk (m²)"
                description="Duvarda bu alana kadar olan boşluk düşülmez; 0 ise hepsi düşülür"
                min={0}
                max={100}
                decimalScale={3}
                decimalSeparator=","
                value={k.wallOpeningThreshold}
                onChange={(v) => degistir({ wallOpeningThreshold: Number(v) })}
              />
              <NumberInput
                label="Sapma uyarısı eşiği (%)"
                description="Modele yazılı hacim geometriden bu orandan çok saparsa uyarılır"
                min={0}
                max={100}
                decimalScale={2}
                decimalSeparator=","
                value={k.deviationTolerancePercent}
                onChange={(v) => degistir({ deviationTolerancePercent: Number(v) })}
              />
            </SimpleGrid>
            <Checkbox label="Betonarme elemanların birbirine değen yüzlerini kalıptan düş" checked={k.deductFormworkContact} onChange={(e) => degistir({ deductFormworkContact: e.currentTarget.checked })} />
            <Text size="sm" fw={600}>
              Donatı oranı (kg/m³ beton)
            </Text>
            <SimpleGrid cols={{ base: 2, sm: 6 }}>
              {donatiAlanlari.map(([alan, etiket]) => (
                <NumberInput key={alan} label={etiket} hideControls min={0} max={1000} decimalScale={1} decimalSeparator="," value={k.rebar[alan]} onChange={(v) => degistir({ rebar: { ...k.rebar, [alan]: Number(v) } })} />
              ))}
            </SimpleGrid>
            <TextInput label="Kaynak" placeholder="Hangi poz tarifi veya şartname maddesi" maxLength={500} value={k.source ?? ''} onChange={(e) => degistir({ source: e.currentTarget.value })} />
            <Checkbox label="Bu kuralları kaynağıyla karşılaştırıp doğruladık" checked={k.isVerified} onChange={(e) => degistir({ isVerified: e.currentTarget.checked })} />
          </Stack>
        </fieldset>
        {duzenleyebilir && (
          <Group>
            <Button type="submit" variant="gold" loading={kaydet.isPending} disabled={!k.name.trim() || (k.isVerified && !k.source?.trim())}>
              Kaydet
            </Button>
          </Group>
        )}
      </Stack>
    </Paper>
  )
}
