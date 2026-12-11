import { notifications } from '@mantine/notifications'

export const basariBildir = (mesaj: string) => notifications.show({ color: 'gold.5', message: mesaj })

export const hataBildir = (hata: unknown) =>
  notifications.show({
    color: 'red',
    className: 'hk-hata',
    title: 'İşlem yapılamadı',
    message: hata instanceof Error ? hata.message : String(hata),
    autoClose: 7000,
  })
