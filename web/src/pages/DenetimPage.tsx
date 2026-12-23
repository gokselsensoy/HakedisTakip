import { Alert, Button, Code, Group, Pagination, Paper, Table, Text } from '@mantine/core'
import { IconShieldCheck } from '@tabler/icons-react'
import { useState } from 'react'
import { useDenetim, useDenetimDogrula } from '../api/hooks'
import { BosDurum, SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { formatZaman, islemEtiketi } from '../lib/format'

export function DenetimPage() {
  const [sayfa, setSayfa] = useState(1)
  const [acik, setAcik] = useState<number | null>(null)
  const sorgu = useDenetim(sayfa)
  const dogrula = useDenetimDogrula()

  return (
    <>
      <SayfaBasligi
        baslik="İşlem kaydı"
        aciklama="Sözleşme ve hakedişlerde yapılan her değişiklik; kayıtlar sonradan değiştirilemez"
        sag={
          <Button variant="default" leftSection={<IconShieldCheck size={16} />} loading={dogrula.isPending} onClick={() => dogrula.mutate()}>
            Kayıtları doğrula
          </Button>
        }
      />
      {dogrula.data && (
        <Alert color={dogrula.data.gecerli ? 'olive' : 'red'} mb="md">
          {dogrula.data.gecerli
            ? `${dogrula.data.kayitSayisi} kaydın tamamı sağlam: her kaydın özeti bir öncekiyle uyuşuyor.`
            : `${dogrula.data.ilkBozukSira}. kayıttan itibaren zincir bozuk. Bu kayıt sonradan değiştirilmiş veya silinmiş olabilir.`}
        </Alert>
      )}
      <Paper withBorder p="md">
        <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
          {sorgu.data?.items.length ? (
            <Table.ScrollContainer minWidth={700}>
              <Table>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th w={70}>Sıra</Table.Th>
                    <Table.Th w={150}>Zaman</Table.Th>
                    <Table.Th>Kullanıcı</Table.Th>
                    <Table.Th>İşlem</Table.Th>
                    <Table.Th w={100} />
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {sorgu.data.items.map((k) => (
                    <Table.Tr key={k.sira}>
                      <Table.Td>{k.sira}</Table.Td>
                      <Table.Td>{formatZaman(k.zaman)}</Table.Td>
                      <Table.Td>{k.kullaniciAdi}</Table.Td>
                      <Table.Td>
                        <Text size="sm">{islemEtiketi[k.islem] ?? k.islem}</Text>
                        {acik === k.sira && (
                          <>
                            <Code block mt="xs" style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>
                              {JSON.stringify(JSON.parse(k.veri), null, 2)}
                            </Code>
                            <Text size="xs" c="dimmed" mt={4} style={{ overflowWrap: 'anywhere' }}>
                              Özet: {k.hash}
                            </Text>
                          </>
                        )}
                      </Table.Td>
                      <Table.Td>
                        <Button size="compact-xs" variant="subtle" aria-expanded={acik === k.sira} onClick={() => setAcik(acik === k.sira ? null : k.sira)}>
                          {acik === k.sira ? 'Gizle' : 'Ayrıntı'}
                        </Button>
                      </Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          ) : (
            <BosDurum>Henüz kayıt yok.</BosDurum>
          )}
          {(sorgu.data?.totalPages ?? 0) > 1 && (
            <Group justify="center" mt="md">
              <Pagination value={sayfa} onChange={setSayfa} total={sorgu.data!.totalPages} />
            </Group>
          )}
        </SorguDurumu>
      </Paper>
    </>
  )
}
