import { notifications } from '@mantine/notifications'

export const basariBildir = (mesaj: string) => notifications.show({ color: 'teal', message: mesaj })

export const hataBildir = (hata: unknown) =>
  notifications.show({
    color: 'red',
    title: 'İşlem yapılamadı',
    message: hata instanceof Error ? hata.message : String(hata),
    autoClose: 7000,
  })
