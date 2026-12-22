import { Anchor, Button, Divider, Paper, PasswordInput, SimpleGrid, Stack, Text, TextInput, Title } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useState } from 'react'
import { useDemoGiris, useGiris, useKayit, useOturumSecenekleri } from '../api/hooks'
import type { Rol } from '../api/types'
import { Logo } from '../components/Logo'
import { rolEtiketi } from '../lib/format'

const demoRolleri: { rol: Rol; aciklama: string }[] = [
  { rol: 'ProjectManager', aciklama: 'Hakedişi onaylar veya reddeder' },
  { rol: 'TechnicalOffice', aciklama: 'Sözleşme ve hakediş hazırlar' },
  { rol: 'Site', aciklama: 'Yalnız metraj girer' },
  { rol: 'Finance', aciklama: 'Kesintileri işler' },
]

export function GirisPage() {
  const secenekler = useOturumSecenekleri()
  const [kayitModu, setKayitModu] = useState(false)
  const demo = useDemoGiris()

  return (
    <main className="hk-giris">
      <Paper withBorder p="xl" w="100%" maw={460}>
        <Logo />
        <Title order={2} mt="lg" mb="md">
          {kayitModu ? 'Firma hesabı oluştur' : 'Giriş yap'}
        </Title>
        {kayitModu ? <KayitFormu /> : <GirisFormu />}
        {secenekler.data?.registrationEnabled && (
          <Text size="sm" mt="md" ta="center">
            {kayitModu ? 'Hesabınız var mı? ' : 'Firmanız kayıtlı değil mi? '}
            <Anchor component="button" type="button" size="sm" onClick={() => setKayitModu(!kayitModu)}>
              {kayitModu ? 'Giriş yapın' : 'Hesap oluşturun'}
            </Anchor>
          </Text>
        )}
        {secenekler.data?.demoLoginEnabled && !kayitModu && (
          <>
            <Divider my="lg" label="veya demo firmasını parolasız gezin" />
            <SimpleGrid cols={{ base: 1, xs: 2 }} spacing="sm">
              {demoRolleri.map(({ rol, aciklama }) => (
                <Button
                  key={rol}
                  variant="default"
                  h="auto"
                  py={10}
                  onClick={() => demo.mutate(rol)}
                  loading={demo.isPending && demo.variables === rol}
                  disabled={demo.isPending && demo.variables !== rol}
                >
                  <span style={{ display: 'grid', whiteSpace: 'normal' }}>
                    {rolEtiketi[rol]}
                    <Text span size="xs" c="dimmed" fw={400}>
                      {aciklama}
                    </Text>
                  </span>
                </Button>
              ))}
            </SimpleGrid>
          </>
        )}
      </Paper>
    </main>
  )
}

function GirisFormu() {
  const giris = useGiris()
  const form = useForm({
    initialValues: { email: '', password: '' },
    validate: { email: (v) => (v.trim() ? null : 'Zorunlu'), password: (v) => (v ? null : 'Zorunlu') },
  })
  return (
    <form onSubmit={form.onSubmit((d) => giris.mutate(d))}>
      <Stack>
        <TextInput label="E-posta" type="email" autoComplete="username" {...form.getInputProps('email')} />
        <PasswordInput label="Parola" autoComplete="current-password" {...form.getInputProps('password')} />
        <Button type="submit" variant="gold" loading={giris.isPending}>
          Giriş yap
        </Button>
      </Stack>
    </form>
  )
}

function KayitFormu() {
  const kayit = useKayit()
  const form = useForm({
    initialValues: { companyName: '', fullName: '', email: '', password: '' },
    validate: {
      companyName: (v) => (v.trim() ? null : 'Zorunlu'),
      fullName: (v) => (v.trim() ? null : 'Zorunlu'),
      email: (v) => (/^\S+@\S+$/.test(v.trim()) ? null : 'Geçerli bir e-posta girin'),
      password: (v) => (v.length >= 10 ? null : 'En az 10 karakter olmalı'),
    },
  })
  return (
    <form onSubmit={form.onSubmit((d) => kayit.mutate(d))}>
      <Stack>
        <TextInput label="Firma adı" autoComplete="organization" {...form.getInputProps('companyName')} />
        <TextInput label="Ad soyad" autoComplete="name" {...form.getInputProps('fullName')} />
        <TextInput label="E-posta" type="email" autoComplete="username" {...form.getInputProps('email')} />
        <PasswordInput label="Parola" description="En az 10 karakter" autoComplete="new-password" {...form.getInputProps('password')} />
        <Button type="submit" variant="gold" loading={kayit.isPending}>
          Hesap oluştur
        </Button>
      </Stack>
    </form>
  )
}
