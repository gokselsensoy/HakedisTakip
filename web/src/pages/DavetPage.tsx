import { Alert, Button, Loader, Paper, PasswordInput, Stack, Text, TextInput, Title } from '@mantine/core'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useDavetBilgisi, useDavetKabul } from '../api/hooks'
import { Logo } from '../components/Logo'
import { rolEtiketi } from '../lib/format'

/** Davet kodu adresin # kısmındadır; bu kısım sunucuya ve erişim günlüklerine gitmez. */
export function DavetPage() {
  const [token] = useState(() => location.hash.slice(1))
  const davet = useDavetBilgisi(token)
  const kabul = useDavetKabul()
  const navigate = useNavigate()
  const [ad, setAd] = useState('')
  const [parola, setParola] = useState('')
  const d = davet.data

  return (
    <main className="hk-giris">
      <Paper withBorder p="xl" w="100%" maw={460}>
        <Logo />
        <Title order={2} mt="lg" mb="md">
          Firma daveti
        </Title>
        {davet.isLoading && <Loader />}
        {(!token || davet.error) && <Alert color="red">{davet.error?.message ?? 'Davet bağlantısı eksik. Bağlantının tamamını kopyaladığınızdan emin olun.'}</Alert>}
        {d && (
          <form
            onSubmit={(e) => {
              e.preventDefault()
              kabul.mutate({ token, fullName: d.hasAccount ? null : ad.trim(), password: parola }, { onSuccess: () => navigate('/', { replace: true }) })
            }}
          >
            <Stack>
              <Text>
                <b>{d.companyName}</b> sizi <b>{rolEtiketi[d.role]}</b> rolüyle davet etti.
              </Text>
              <TextInput label="E-posta" value={d.email} readOnly autoComplete="username" />
              {!d.hasAccount && <TextInput label="Ad soyad" required autoComplete="name" value={ad} onChange={(e) => setAd(e.currentTarget.value)} />}
              <PasswordInput
                label="Parola"
                description={d.hasAccount ? 'Bu e-postayla zaten hesabınız var; onun parolasını girin.' : 'Yeni hesabınız için bir parola belirleyin.'}
                required
                autoComplete={d.hasAccount ? 'current-password' : 'new-password'}
                value={parola}
                onChange={(e) => setParola(e.currentTarget.value)}
              />
              <Button type="submit" variant="gold" loading={kabul.isPending}>
                Daveti kabul et
              </Button>
            </Stack>
          </form>
        )}
      </Paper>
    </main>
  )
}
