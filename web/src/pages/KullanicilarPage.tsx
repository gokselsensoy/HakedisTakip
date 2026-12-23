import { ActionIcon, Alert, Button, Code, CopyButton, Group, Paper, Select, Stack, Table, Text, TextInput, Title } from '@mantine/core'
import { modals } from '@mantine/modals'
import { IconSend, IconTrash } from '@tabler/icons-react'
import { useState } from 'react'
import { useDavetEt, useDavetIptal, useRolDegistir, useUyeCikar, useUyeler } from '../api/hooks'
import type { Rol } from '../api/types'
import { SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { basariBildir } from '../lib/bildirim'
import { formatTarih, rolEtiketi } from '../lib/format'
import { useKullanici } from '../lib/oturum'

const roller = (Object.keys(rolEtiketi) as Rol[]).map((r) => ({ value: r, label: rolEtiketi[r] }))

export function KullanicilarPage() {
  const ben = useKullanici()
  const sorgu = useUyeler()
  const davet = useDavetEt()
  const iptal = useDavetIptal()
  const rolDegistir = useRolDegistir()
  const cikar = useUyeCikar()
  const [eposta, setEposta] = useState('')
  const [rol, setRol] = useState<Rol>('TechnicalOffice')
  const baglanti = davet.data && `${location.origin}/davet#${davet.data.token}`

  return (
    <>
      <SayfaBasligi baslik="Kullanıcılar" aciklama={`${ben.companyName} firmasının kullanıcıları ve rolleri`} />
      <Stack gap="lg">
        {ben.isDemo ? (
          <Alert color="gold">Demo firmasında kullanıcılar değiştirilemez.</Alert>
        ) : (
          <Paper withBorder p="md">
            <Title order={4} className="hk-section-title" mb="sm">
              Kullanıcı davet et
            </Title>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                davet.mutate({ email: eposta.trim(), role: rol }, { onSuccess: () => setEposta('') })
              }}
            >
              <Group align="flex-end" gap="xs">
                <TextInput type="email" label="E-posta" required withAsterisk={false} style={{ flex: 1, minWidth: 200 }} value={eposta} onChange={(e) => setEposta(e.currentTarget.value)} />
                <Select label="Rol" data={roller} allowDeselect={false} value={rol} onChange={(v) => setRol(v as Rol)} />
                <Button type="submit" variant="gold" leftSection={<IconSend size={16} />} loading={davet.isPending}>
                  Davet bağlantısı oluştur
                </Button>
              </Group>
            </form>
            {baglanti && (
              <Alert color="olive" mt="md" title="Bağlantıyı davet ettiğiniz kişiye iletin">
                <Text size="sm" mb="xs">
                  Uygulama e-posta göndermez. Bağlantı 7 gün geçerlidir ve yalnız bir kez gösterilir.
                </Text>
                <Group gap="xs" wrap="nowrap">
                  <Code style={{ overflowWrap: 'anywhere' }}>{baglanti}</Code>
                  <CopyButton value={baglanti}>
                    {({ copied, copy }) => (
                      <Button size="xs" variant="light" onClick={copy}>
                        {copied ? 'Kopyalandı' : 'Kopyala'}
                      </Button>
                    )}
                  </CopyButton>
                </Group>
              </Alert>
            )}
          </Paper>
        )}
        <Paper withBorder p="md">
          <SorguDurumu yukleniyor={sorgu.isLoading} hata={sorgu.error}>
            <Table.ScrollContainer minWidth={600}>
              <Table>
                <Table.Thead>
                  <Table.Tr>
                    <Table.Th>Ad</Table.Th>
                    <Table.Th>E-posta</Table.Th>
                    <Table.Th w={200}>Rol</Table.Th>
                    <Table.Th w={40} />
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {sorgu.data?.members.map((u) => (
                    <Table.Tr key={u.userId}>
                      <Table.Td fw={600}>
                        {u.fullName}
                        {u.userId === ben.id && ' (siz)'}
                      </Table.Td>
                      <Table.Td>{u.email}</Table.Td>
                      <Table.Td>
                        <Select
                          size="xs"
                          aria-label={`${u.fullName} rolü`}
                          data={roller}
                          allowDeselect={false}
                          disabled={ben.isDemo || rolDegistir.isPending}
                          value={u.role}
                          onChange={(v) => v && v !== u.role && rolDegistir.mutate({ userId: u.userId, role: v as Rol }, { onSuccess: () => basariBildir('Rol değiştirildi.') })}
                        />
                      </Table.Td>
                      <Table.Td>
                        {!ben.isDemo && (
                          <ActionIcon
                            color="red"
                            variant="subtle"
                            aria-label={`${u.fullName} kullanıcısını çıkar`}
                            onClick={() =>
                              modals.openConfirmModal({
                                title: `${u.fullName} firmadan çıkarılsın mı?`,
                                children: <Text size="sm">Bu firmanın verilerine artık erişemez. Yaptığı işlemlerin kaydı silinmez.</Text>,
                                labels: { confirm: 'Çıkar', cancel: 'Vazgeç' },
                                confirmProps: { color: 'red' },
                                onConfirm: () => cikar.mutate(u.userId, { onSuccess: () => basariBildir('Kullanıcı çıkarıldı.') }),
                              })
                            }
                          >
                            <IconTrash size={16} />
                          </ActionIcon>
                        )}
                      </Table.Td>
                    </Table.Tr>
                  ))}
                  {sorgu.data?.invitations.map((d) => (
                    <Table.Tr key={d.id}>
                      <Table.Td c="dimmed">Davet bekliyor</Table.Td>
                      <Table.Td>{d.email}</Table.Td>
                      <Table.Td>
                        {rolEtiketi[d.role]}
                        <Text size="xs" c="dimmed">
                          Son gün: {formatTarih(d.expiresAt)}
                        </Text>
                      </Table.Td>
                      <Table.Td>
                        <ActionIcon color="red" variant="subtle" aria-label={`${d.email} davetini iptal et`} loading={iptal.isPending && iptal.variables === d.id} onClick={() => iptal.mutate(d.id)}>
                          <IconTrash size={16} />
                        </ActionIcon>
                      </Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Table.ScrollContainer>
          </SorguDurumu>
        </Paper>
      </Stack>
    </>
  )
}
