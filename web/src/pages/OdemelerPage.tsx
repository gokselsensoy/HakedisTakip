import { Paper, SegmentedControl, SimpleGrid, Stack, Table, Text, Title } from '@mantine/core'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useOdemeRaporu } from '../api/hooks'
import type { OdemeRaporu } from '../api/types'
import { BosDurum, OdemeDurumRozeti, OzetKarti, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { formatPara, formatTarih, odemeBelgesiEtiketi } from '../lib/format'

export function OdemelerPage() {
  const sorgu = useOdemeRaporu()
  return (
    <>
      <SayfaBasligi baslik="Ödemeler" aciklama="Onaylı hakedişlerin ödeme durumu, vadeler ve taşeronlardan kesilen teminat" />
      <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
        {sorgu.data &&
          (sorgu.data.hakedisler.length ? (
            <Rapor rapor={sorgu.data} />
          ) : (
            <Paper withBorder p="md">
              <BosDurum>Henüz onaylı hakediş yok. Hakediş onaylanınca ödemesi burada izlenir.</BosDurum>
            </Paper>
          ))}
      </SorguDurumu>
    </>
  )
}

function Rapor({ rapor: r }: { rapor: OdemeRaporu }) {
  const navigate = useNavigate()
  const [gorunum, setGorunum] = useState('bekleyen')
  const topla = (alan: 'bekleyen' | 'geciken' | 'odenen' | 'teminatBakiyesi' | 'iadeEdilebilirTeminat') => r.projeler.reduce((t, p) => t + p[alan], 0)
  const satirlar = r.hakedisler.filter((h) => gorunum === 'tumu' || (gorunum === 'geciken' ? h.ozet.gecikmeGunu > 0 : h.ozet.kalan > 0))

  return (
    <Stack gap="lg">
      <SimpleGrid cols={{ base: 1, xs: 2, xl: 4 }}>
        <OzetKarti etiket="Bekleyen ödeme" deger={formatPara(topla('bekleyen'))} alt={`${r.hakedisler.filter((h) => h.ozet.kalan > 0).length} hakediş`} tur="hero" />
        <OzetKarti etiket="Vadesi geçen" deger={formatPara(topla('geciken'))} alt={`${r.hakedisler.filter((h) => h.ozet.gecikmeGunu > 0).length} hakediş`} tur="kesinti" />
        <OzetKarti etiket="Ödenen" deger={formatPara(topla('odenen'))} />
        <OzetKarti etiket="Teminat bakiyesi" deger={formatPara(topla('teminatBakiyesi'))} alt={`İade edilebilir: ${formatPara(topla('iadeEdilebilirTeminat'))}`} />
      </SimpleGrid>

      <Paper withBorder p="md">
        <Title order={4} className="hk-section-title" mb="sm">
          Projeler
        </Title>
        <Table.ScrollContainer minWidth={760}>
          <Table>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Proje</Table.Th>
                <Table.Th ta="right">Ödenecek</Table.Th>
                <Table.Th ta="right">Ödenen</Table.Th>
                <Table.Th ta="right">Bekleyen</Table.Th>
                <Table.Th ta="right">Vadesi geçen</Table.Th>
                <Table.Th ta="right">Teminat bakiyesi</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {r.projeler.map((p) => (
                <Table.Tr key={p.projeId}>
                  <Table.Td>
                    <b>{p.ad}</b>
                    <Text size="xs" c="dimmed">
                      {p.kod}
                    </Text>
                  </Table.Td>
                  <Table.Td ta="right">{formatPara(p.odenecek)}</Table.Td>
                  <Table.Td ta="right">{formatPara(p.odenen)}</Table.Td>
                  <Table.Td ta="right" fw={600}>
                    {formatPara(p.bekleyen)}
                  </Table.Td>
                  <Table.Td ta="right" c={p.geciken > 0 ? 'red' : undefined}>
                    {formatPara(p.geciken)}
                  </Table.Td>
                  <Table.Td ta="right">{formatPara(p.teminatBakiyesi)}</Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      </Paper>

      <Paper withBorder p="md">
        <SegmentedControl
          mb="md"
          value={gorunum}
          onChange={setGorunum}
          data={[
            { value: 'bekleyen', label: 'Bekleyen' },
            { value: 'geciken', label: 'Vadesi geçen' },
            { value: 'tumu', label: 'Tümü' },
          ]}
        />
        {satirlar.length ? (
          <Table.ScrollContainer minWidth={860}>
            <Table highlightOnHover>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Hakediş</Table.Th>
                  <Table.Th>Taşeron</Table.Th>
                  <Table.Th>Son ödeme günü</Table.Th>
                  <Table.Th>Durum</Table.Th>
                  <Table.Th ta="right">Kalan</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {satirlar.map((h) => (
                  <Table.Tr key={h.hakedisId} style={{ cursor: 'pointer' }} onClick={() => navigate(`/hakedisler/${h.hakedisId}`)}>
                    <Table.Td>
                      <b>
                        {h.sozlesmeNo} / {h.donemNo}
                      </b>
                      {h.kesin && ' (kesin)'}
                      <Text size="xs" c="dimmed">
                        {h.projeAdi}
                      </Text>
                    </Table.Td>
                    <Table.Td>{h.taseronUnvani}</Table.Td>
                    <Table.Td>{h.ozet.kalan > 0 ? (h.ozet.sonGun ? formatTarih(h.ozet.sonGun) : 'Fatura bekleniyor') : '—'}</Table.Td>
                    <Table.Td>
                      <OdemeDurumRozeti ozet={h.ozet} />
                      {h.ozet.eksikBelgeler.length > 0 && (
                        <Text size="xs" c="dimmed">
                          Eksik: {h.ozet.eksikBelgeler.map((b) => odemeBelgesiEtiketi[b]).join(', ')}
                        </Text>
                      )}
                    </Table.Td>
                    <Table.Td ta="right" fw={600}>
                      {formatPara(h.ozet.kalan)}
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          </Table.ScrollContainer>
        ) : (
          <BosDurum>Bu görünümde hakediş yok.</BosDurum>
        )}
      </Paper>
    </Stack>
  )
}
