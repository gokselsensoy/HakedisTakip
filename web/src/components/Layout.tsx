import { AppShell, Burger, Group, NavLink, Text, ThemeIcon } from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import { IconBuildingSkyscraper, IconFileInvoice, IconUsersGroup } from '@tabler/icons-react'
import { Link, Outlet, useLocation } from 'react-router-dom'

const menu = [
  { yol: '/sozlesmeler', etiket: 'Sözleşmeler & Hakedişler', ikon: IconFileInvoice },
  { yol: '/projeler', etiket: 'Projeler', ikon: IconBuildingSkyscraper },
  { yol: '/taseronlar', etiket: 'Taşeronlar', ikon: IconUsersGroup },
]

export function Layout() {
  const [acik, { toggle, close }] = useDisclosure()
  const { pathname } = useLocation()
  // Hakediş detayı da sözleşmeler menüsüne aittir.
  const aktifYol = pathname.startsWith('/hakedisler') ? '/sozlesmeler' : pathname

  return (
    <AppShell header={{ height: 56 }} navbar={{ width: 250, breakpoint: 'sm', collapsed: { mobile: !acik } }} padding="lg">
      <AppShell.Header>
        <Group h="100%" px="md" gap="sm">
          <Burger opened={acik} onClick={toggle} hiddenFrom="sm" size="sm" />
          <ThemeIcon size="md" variant="filled">
            <IconFileInvoice size={18} />
          </ThemeIcon>
          <Text fw={700}>Hakediş Takip</Text>
        </Group>
      </AppShell.Header>

      <AppShell.Navbar p="sm">
        {menu.map(({ yol, etiket, ikon: Ikon }) => (
          <NavLink
            key={yol}
            component={Link}
            to={yol}
            label={etiket}
            leftSection={<Ikon size={18} stroke={1.6} />}
            active={aktifYol.startsWith(yol)}
            onClick={close}
            style={{ borderRadius: 'var(--mantine-radius-md)' }}
          />
        ))}
      </AppShell.Navbar>

      <AppShell.Main bg="var(--mantine-color-gray-0)">
        <Outlet />
      </AppShell.Main>
    </AppShell>
  )
}
