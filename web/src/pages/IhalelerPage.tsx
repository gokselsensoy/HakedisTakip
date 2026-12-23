import { Button, Modal, Paper, Select, Stack, Table, Text, TextInput } from '@mantine/core'
import { DateInput } from '@mantine/dates'
import { IconPlus } from '@tabler/icons-react'
import dayjs from 'dayjs'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useProjeler } from '../api/hooks'
import { useIhaleler, useIhaleOlustur } from '../api/ihale'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { formatTarih } from '../lib/format'
import { useYetki } from '../lib/oturum'

export function IhalelerPage() {
  const sorgu = useIhaleler()
  const duzenleyebilir = useYetki('ManageContracts')
  const [yeniAcik, setYeniAcik] = useState(false)
  return (
    <>
      <SayfaBasligi
        baslik="İhaleler"
        aciklama="Cetvel, tarif, şartname ve teklif arasındaki uyumsuzluklar"
        sag={
          duzenleyebilir && (
            <Button variant="gold" leftSection={<IconPlus size={16} />} onClick={() => setYeniAcik(true)}>
              Yeni ihale
            </Button>
          )
        }
      />
      <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
        <Paper withBorder p="md">
          {sorgu.data?.length ? (
            <Table.ScrollContainer minWidth={600}>
              <Table highlightOnHover>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>İhale</Table.Th>
                    <Table.Th>Proje</Table.Th>
                    <Table.Th>Fiyat tarihi</Table.Th>
                    <Table.Th ta="right">Belge</Table.Th>
                    <Table.Th>Durum</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {sorgu.data.map((i) => (
                    <Table.Tr key={i.id}>
                      <Table.Td>
                        <Link to={`/ihaleler/${i.id}`}>{i.name}</Link>
                        {i.registrationNo && (
                          <Text size="xs" c="dimmed">
                            İKN {i.registrationNo}
                          </Text>
                        )}
                      </Table.Td>
                      <Table.Td>{i.projectName}</Table.Td>
                      <Table.Td>{formatTarih(i.priceDate)}</Table.Td>
                      <Table.Td ta="right">{i.documents.length}</Table.Td>
                      <Table.Td>
                        <span className={`hk-tag ${i.contractId ? 'onayli' : 'taslak'}`}>
                          {i.contractId ? 'Sözleşmeye aktarıldı' : i.documents.some((d) => d.isOffer) ? 'Teklif yüklendi' : 'Hazırlanıyor'}
                        </span>
                      </Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          ) : (
            <BosDurum>Henüz ihale yok. İhaleyi ekleyip birim fiyat teklif cetvelini ve şartnameyi yükleyin.</BosDurum>
          )}
        </Paper>
      </SorguDurumu>
      {yeniAcik && <YeniIhaleModal onKapat={() => setYeniAcik(false)} />}
    </>
  )
}

function YeniIhaleModal({ onKapat }: { onKapat: () => void }) {
  const projeler = useProjeler(1, undefined, 100)
  const olustur = useIhaleOlustur()
  const navigate = useNavigate()
  const [proje, setProje] = useState<string | null>(null)
  const [ad, setAd] = useState('')
  const [ikn, setIkn] = useState('')
  const [tarih, setTarih] = useState<string | null>(dayjs().format('YYYY-MM-DD'))
  return (
    <Modal opened onClose={onKapat} title="Yeni ihale">
      <form
        onSubmit={(e) => {
          e.preventDefault()
          olustur.mutate(
            { projectId: proje!, name: ad.trim(), registrationNo: ikn.trim() || null, priceDate: tarih! },
            { onSuccess: (id) => navigate(`/ihaleler/${id}`) },
          )
        }}
      >
        <Stack>
          <Select label="Proje" searchable data={projeler.data?.items.map((p) => ({ value: p.id, label: `${p.code} — ${p.name}` })) ?? []} value={proje} onChange={setProje} />
          <TextInput label="İşin adı" maxLength={300} value={ad} onChange={(e) => setAd(e.currentTarget.value)} />
          <TextInput label="İhale kayıt numarası" description="İsteğe bağlı" placeholder="2026/123456" maxLength={30} value={ikn} onChange={(e) => setIkn(e.currentTarget.value)} />
          <DateInput label="Birim fiyat tarihi" description="Pozlar bu tarihte geçerli fiyat listesiyle karşılaştırılır" valueFormat="DD.MM.YYYY" value={tarih} onChange={setTarih} />
          <Button type="submit" variant="gold" disabled={!proje || !ad.trim() || !tarih} loading={olustur.isPending}>
            Oluştur
          </Button>
        </Stack>
      </form>
    </Modal>
  )
}
