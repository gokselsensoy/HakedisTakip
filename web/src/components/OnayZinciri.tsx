import { Group, Paper, Table, Text, Title } from '@mantine/core'
import { IconArrowRight, IconCheck } from '@tabler/icons-react'
import type { Hakedis } from '../api/types'
import { asamaEtiketi, formatZaman, onayIslemiEtiketi } from '../lib/format'

/** Hakedişin geçtiği ve geçeceği onay aşamaları ile işlem geçmişi. */
export function OnayZinciri({ hakedis: h }: { hakedis: Hakedis }) {
  const bekleyen = h.bekleyenAsama ? h.onayAsamalari.indexOf(h.bekleyenAsama) : h.durum === 'Onaylandi' ? h.onayAsamalari.length : -1
  return (
    <Paper withBorder p="md">
      <Title order={4} className="hk-section-title" mb="sm">
        Onay süreci
      </Title>
      <Group gap="xs" mb={h.onayKayitlari.length ? 'md' : 0}>
        {h.onayAsamalari.map((a, i) => (
          <Group key={a} gap="xs">
            {i > 0 && <IconArrowRight size={14} color="var(--mantine-color-dimmed)" aria-hidden />}
            <span className={`hk-tag ${i < bekleyen ? 'onayli' : i === bekleyen ? 'bekliyor' : 'taslak'}`}>
              {i < bekleyen && <IconCheck size={12} aria-hidden />} {asamaEtiketi[a]}
              {i === bekleyen && ' · bekliyor'}
            </span>
          </Group>
        ))}
      </Group>
      {h.onayKayitlari.length > 0 && (
        <Table>
          <Table.Tbody>
            {h.onayKayitlari.map((k) => (
              <Table.Tr key={k.sira}>
                <Table.Td w={140}>
                  <Text size="sm" c="dimmed">
                    {formatZaman(k.tarih)}
                  </Text>
                </Table.Td>
                <Table.Td>
                  <Text size="sm" fw={600} c={k.islem === 'Reddedildi' ? 'red' : undefined}>
                    {onayIslemiEtiketi[k.islem]}
                    {k.asama && ` — ${asamaEtiketi[k.asama]}`}
                  </Text>
                  {k.not && <Text size="sm">{k.not}</Text>}
                </Table.Td>
                <Table.Td>{k.kullaniciAdi}</Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      )}
    </Paper>
  )
}
