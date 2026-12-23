import { Alert, Button, Group, Paper, Table, Text, Title } from '@mantine/core'
import { IconRefresh } from '@tabler/icons-react'
import { useFiyatFarkiHesapla } from '../api/hooks'
import type { Hakedis } from '../api/types'
import { basariBildir } from '../lib/bildirim'
import { fiyatFarkiTuruEtiketi, formatAy, formatPara } from '../lib/format'
import { useYetki } from '../lib/oturum'
import { BosDurum } from './Ortak'

const pnBicimi = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 6 })

export function FiyatFarkiBolumu({ hakedis: h }: { hakedis: Hakedis }) {
  const hesapla = useFiyatFarkiHesapla(h.id)
  const hesaplayabilir = useYetki('EnterQuantities') && h.durum === 'Taslak'
  return (
    <Paper withBorder p="md">
      <Group justify="space-between" mb="sm">
        <div>
          <Title order={4} className="hk-section-title">
            Fiyat farkı
          </Title>
          <Text size="sm" c="dimmed">
            F = An × B × (Pn − 1). İş programının gerisindeki işte iki aydan Pn’i düşük olan kullanılır.
          </Text>
        </div>
        {hesaplayabilir && (
          <Button
            variant="light"
            leftSection={<IconRefresh size={16} />}
            loading={hesapla.isPending}
            onClick={() => hesapla.mutate(undefined, { onSuccess: () => basariBildir('Fiyat farkı güncel endekslerle hesaplandı.') })}
          >
            Yeniden hesapla
          </Button>
        )}
      </Group>
      {h.fiyatFarkiBekliyor && h.durum === 'Taslak' && (
        <Alert color="gold" mb="sm">
          Bu dönemin endeksleri henüz girilmemiş. Hakediş fiyat farksız devam edebilir; endeksler girilince fark sonraki hakedişte
          ayrıca hesaplanır.
        </Alert>
      )}
      {h.fiyatFarklari.length ? (
        <Table.ScrollContainer minWidth={760}>
          <Table>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Tür</Table.Th>
                <Table.Th>Dönem</Table.Th>
                <Table.Th>İş programı ayı</Table.Th>
                <Table.Th>Endeks ayı</Table.Th>
                <Table.Th ta="right">İş tutarı</Table.Th>
                <Table.Th ta="right">Düşülen avans</Table.Th>
                <Table.Th ta="right">Pn</Table.Th>
                <Table.Th ta="right">Fiyat farkı</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {h.fiyatFarklari.map((f) => (
                <Table.Tr key={`${f.tur}-${f.kaynakDonemNo}-${f.planAyi}`}>
                  <Table.Td>{fiyatFarkiTuruEtiketi[f.tur]}</Table.Td>
                  <Table.Td>{f.kaynakDonemNo}</Table.Td>
                  <Table.Td>{formatAy(f.planAyi)}</Table.Td>
                  <Table.Td>{formatAy(f.endeksAyi)}</Table.Td>
                  <Table.Td ta="right">{formatPara(f.isTutari)}</Table.Td>
                  <Table.Td ta="right">{formatPara(f.dusulenAvans)}</Table.Td>
                  <Table.Td ta="right">{pnBicimi.format(f.pn)}</Table.Td>
                  <Table.Td ta="right" fw={600} c={f.tutar < 0 ? 'red' : undefined}>
                    {formatPara(f.tutar)}
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      ) : (
        !h.fiyatFarkiBekliyor && <BosDurum>Bu dönem için fiyat farkı yok.</BosDurum>
      )}
    </Paper>
  )
}
