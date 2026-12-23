import { Anchor, Button, Paper, SimpleGrid, Skeleton, Text, Title } from '@mantine/core'
import { IconArrowRight } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { useHakedisler, useIsDegisiklikleri, useProjeler, useSozlesmeler } from '../api/hooks'
import { useIhaleler } from '../api/ihale'
import { useModeller } from '../api/takeoff'
import { SayfaBasligi, SorguDurumu } from '../components/Ortak'
import { formatPara } from '../lib/format'
import { useKullanici } from '../lib/oturum'

/** Demo verisindeki tamamlanmış örnek projenin kodu (src/Host/WebApi/Demo/DemoChain.cs). */
const ORNEK_PROJE = 'KRES-01'

/** Demo ziyaretçisinin ilk gördüğü sayfa: bir işi ihaleden ödemeye adım adım gezdirir. */
export function TurPage() {
  const kullanici = useKullanici()
  const projeler = useProjeler(1, ORNEK_PROJE)
  const proje = projeler.data?.items.find((p) => p.code === ORNEK_PROJE)
  return (
    <>
      <SayfaBasligi
        baslik="İhaleden ödemeye bir iş"
        aciklama={`${proje?.name ?? 'Örnek proje'} üzerinden yaklaşık 5 dakikalık tur. Kurum, miktar ve fiyatlar uydurmadır.`}
      />
      <SorguDurumu yukleniyor={projeler.isLoading} hata={projeler.error}>
        {proje ? <Adimlar projeId={proje.id} /> : <Text c="dimmed">Örnek proje bulunamadı; demo verisi yenilendiğinde gelir.</Text>}
      </SorguDurumu>

      <Title order={4} className="hk-section-title" mt="xl" mb="sm">
        Kendiniz deneyin
      </Title>
      <SimpleGrid cols={{ base: 1, md: 3 }}>
        <Deneme baslik="Hatalı teklifi inceleyin" yol="/ihaleler">
          “Örnek Mahalle Kreşi yapım işi” ihalesinde teklif bilerek hatalıdır. Bulgulardan birine basınca belgenin ilgili sayfası açılır.
        </Deneme>
        <Deneme baslik="Bir tasarım değişikliğini onaylayın" yol="/modeller">
          “Statik ve mimari model”de Rev A ile Rev B henüz onaylanmadı. Farkı açıp iş değişikliği taslağına çevirin.
        </Deneme>
        <Deneme baslik="Bir sözleşmeyi kapatın" yol="/sozlesmeler">
          TS-2026-002 sözleşmesinin geçici kabulü yapıldı. Teminatın yarısını iade edip kesin hakediş açın.
        </Deneme>
      </SimpleGrid>
      <Text size="sm" c="dimmed" mt="lg">
        Şu an {kullanici.fullName} olarak geziyorsunuz; her rol yalnız kendi işini yapabilir. Çıkış yapıp başka bir rol seçebilirsiniz. Demo ortaktır:
        başka ziyaretçilerin yaptığı değişiklikleri de görebilirsiniz.
      </Text>
    </>
  )
}

function Adimlar({ projeId }: { projeId: string }) {
  const ihaleler = useIhaleler()
  const modeller = useModeller()
  const sozlesmeler = useSozlesmeler(1, projeId)
  const ihale = ihaleler.data?.find((i) => i.projectId === projeId)
  const sozlesme = sozlesmeler.data?.items.find((s) => s.id === ihale?.contractId) ?? sozlesmeler.data?.items[0]
  const revizyonlar = modeller.data?.find((m) => m.projectId === projeId)?.revisions ?? []
  const [ilkRev, sonRev] = [...revizyonlar].sort((a, b) => a.number - b.number)

  if (ihaleler.isLoading || modeller.isLoading || sozlesmeler.isLoading) return <Skeleton h={420} radius="lg" />
  return (
    <ol className="hk-tur">
      <Adim no={1} baslik="İhale dosyası kontrol edildi" yol={ihale && `/ihaleler/${ihale.id}`} dugme="Bulguları gör">
        Cetvel, şartname ve teklif karşılaştırıldı. Cetvelde atlanan sıra, tarifi olmayan poz ve şartname ile sözleşme arasındaki çelişki sayfa
        numarasıyla listelendi. Teklifin kendisi hatasız olduğu için sözleşmeye aktarılabildi.
      </Adim>
      <Adim no={2} baslik="Teklif sözleşmeye dönüştü" yol={sozlesme && `/sozlesmeler/${sozlesme.id}`} dugme="Sözleşmeyi aç">
        On iki kalem, miktar ve fiyatlarıyla teklifte yazdığı gibi geldi. Listenin sonraki pozu (15.160.1004) 4. adımdaki tasarım değişikliğiyle eklendi.
      </Adim>
      <Adim no={3} baslik="Metraj modelden çıktı" yol={ilkRev && `/modeller/${ilkRev.id}`} dugme="Modeli 3B gör">
        IFC modelindeki 138 elemanın beton, kalıp, donatı ve duvar miktarı pozlara dağıtıldı. Bir elemana tıklayınca hangi poza ne kadar girdiği görünür.
      </Adim>
      <Adim no={4} baslik="Tasarım değişti, farkı hesaplandı" yol={ilkRev && sonRev && `/modeller/${sonRev.id}/fark?baz=${ilkRev.id}`} dugme="Revizyon farkını gör">
        Bir kolon büyüdü, bir duvar kalktı, bir duvara pencere açıldı. {sozlesme && <DegisiklikTutari sozlesmeId={sozlesme.id} />}
      </Adim>
      {sozlesme ? (
        <HakedisAdimlari sozlesmeId={sozlesme.id} />
      ) : (
        <Adim no={5} baslik="Hakedişler" dugme="">
          Örnek sözleşme silinmiş.
        </Adim>
      )}
    </ol>
  )
}

function DegisiklikTutari({ sozlesmeId }: { sozlesmeId: string }) {
  const degisiklik = useIsDegisiklikleri(sozlesmeId).data?.find((d) => d.kaynakRef?.startsWith('takeoff:'))
  if (!degisiklik) return null
  return (
    <>
      Fark, sözleşme fiyatlarıyla <b>{formatPara(degisiklik.netTutar)}</b> tutarında bir iş değişikliği oldu; fark sayfası aynı miktarları birim fiyat listesiyle hesaplar.
    </>
  )
}

function HakedisAdimlari({ sozlesmeId }: { sozlesmeId: string }) {
  const hakedisler = [...(useHakedisler(sozlesmeId).data?.items ?? [])].sort((a, b) => a.donemNo - b.donemNo)
  const [ilk, ikinci] = hakedisler
  return (
    <>
      <Adim no={5} baslik="İlk ayın işi ödendi" yol={ilk && `/hakedisler/${ilk.id}`} dugme="1. hakedişi aç">
        Temel ve zemin kat betonu modelden metraj cetveline alındı; KDV tevkifatı ve teminat kesildi.{' '}
        {ilk && (
          <>
            Ödenecek tutar <b>{formatPara(ilk.netOdenecekTutar)}</b> oldu.
          </>
        )}{' '}
        Belgeler tamamlanınca ödeme kaydedildi. Raporu PDF, faturayı UBL-TR taslağı olarak indirebilirsiniz.
      </Adim>
      <Adim no={6} baslik="İkinci ay onay bekliyor" yol={ikinci && `/hakedisler/${ikinci.id}`} dugme="2. hakedişi aç">
        Beton metrajını açın: büyüyen S-Z-6 kolonu ilk ay küçük haliyle ödenmişti, bu ay yalnız farkı geldi. Proje müdürü olarak girdiyseniz hakedişi
        onaylayabilir veya gerekçeyle geri çevirebilirsiniz.
      </Adim>
    </>
  )
}

function Adim({ no, baslik, yol, dugme, children }: { no: number; baslik: string; yol?: string | false; dugme: string; children: ReactNode }) {
  return (
    <li>
      <span className="hk-tur-no" aria-hidden>
        {no}
      </span>
      <Paper withBorder p="md">
        <Title order={4} className="hk-section-title">
          {baslik}
        </Title>
        <Text size="sm" my="xs">
          {children}
        </Text>
        {yol && (
          <Button component={Link} to={yol} variant={no === 1 ? 'gold' : 'default'} size="xs" rightSection={<IconArrowRight size={15} />}>
            {dugme}
          </Button>
        )}
      </Paper>
    </li>
  )
}

function Deneme({ baslik, yol, children }: { baslik: string; yol: string; children: ReactNode }) {
  return (
    <Paper withBorder p="md">
      <Anchor component={Link} to={yol} fw={600}>
        {baslik}
      </Anchor>
      <Text size="sm" mt={4}>
        {children}
      </Text>
    </Paper>
  )
}
