import { Alert, Center, Loader, Stack, Text } from '@mantine/core'
import * as OBC from '@thatopen/components'
import type * as FRAGS from '@thatopen/fragments'
import workerUrl from '@thatopen/fragments/worker?url'
import { useEffect, useRef, useState } from 'react'
import * as THREE from 'three'

export interface Boya {
  renk: string
  /** 0-1; 1'den küçükse eleman hayalet gibi görünür. */
  opaklik?: number
}

export interface GorunenModel {
  revizyonId: string
  /** Verilirse yalnız bu GlobalId'ler görünür (ör. silinen elemanlar için eski model). */
  yalniz?: string[]
  /** GlobalId → boya */
  boyalar: Record<string, Boya>
}

const SECIM: Boya = { renk: '#c9a84c' }

const malzeme = ({ renk, opaklik = 1 }: Boya) =>
  ({ color: new THREE.Color(renk), renderedFaces: 0, opacity: opaklik, transparent: opaklik < 1 }) as FRAGS.MaterialDefinition

/**
 * IFC dosyasını tarayıcıda açar ve elemanları GlobalId'ye göre boyar. Kütüphane büyük olduğu için bu dosya yalnız
 * görüntüleyici açılınca yüklenir (React.lazy).
 */
export default function IfcGoruntuleyici({ modeller, secili, onSec, yukseklik = 520 }: {
  modeller: GorunenModel[]
  secili: string | null
  onSec: (globalId: string | null) => void
  yukseklik?: number
}) {
  const kap = useRef<HTMLDivElement>(null)
  const sahne = useRef<{ fragments: OBC.FragmentsManager; modeller: Map<string, FRAGS.FragmentsModel> } | null>(null)
  const secimBildir = useRef(onSec)
  const kimlikler = modeller.map((m) => m.revizyonId).join(',')
  const [sonuc, setSonuc] = useState<{ kimlikler: string; durum: string } | null>(null)
  /** 'yukleniyor', 'hazir' veya hata metni. Başka revizyona geçilince eski sonuç geçersizdir. */
  const durum = sonuc?.kimlikler === kimlikler ? sonuc.durum : 'yukleniyor'

  useEffect(() => {
    secimBildir.current = onSec
  }, [onSec])

  // Sahneyi kurar ve dosyaları açar; yalnız gösterilen revizyonlar değişince baştan yapılır.
  useEffect(() => {
    let iptal = false
    const alan = kap.current!
    const components = new OBC.Components()
    const setDurum = (d: string) => setSonuc({ kimlikler, durum: d })

    const kur = async () => {
      const world = components.get(OBC.Worlds).create<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>()
      world.scene = new OBC.SimpleScene(components)
      world.renderer = new OBC.SimpleRenderer(components, alan)
      world.camera = new OBC.SimpleCamera(components)
      components.init()
      world.scene.setup()
      world.scene.three.background = new THREE.Color('#f5f3ee')

      const fragments = components.get(OBC.FragmentsManager)
      fragments.init(workerUrl)
      world.camera.controls.addEventListener('rest', () => fragments.core.update(true))
      world.camera.controls.addEventListener('update', () => fragments.core.update())

      const loader = components.get(OBC.IfcLoader)
      await loader.setup({ autoSetWasm: false, wasm: { path: '/web-ifc/', absolute: true } }) // bkz. vite.config.ts

      const acilan = new Map<string, FRAGS.FragmentsModel>()
      const kutu = new THREE.Box3()
      for (const id of kimlikler.split(',')) {
        const yanit = await fetch(`/api/takeoff/revisions/${id}/file`)
        if (!yanit.ok) throw new Error('Model dosyası indirilemedi.')
        const veri = new Uint8Array(await yanit.arrayBuffer())
        if (iptal) return
        const model = await loader.load(veri, false, id)
        if (iptal) return
        model.useCamera(world.camera.three)
        world.scene.three.add(model.object)
        acilan.set(id, model)
        kutu.union(model.box)
      }
      const merkez = kutu.getCenter(new THREE.Vector3())
      // Dar ekranda (telefon) model enine sığsın diye daha uzaktan bakılır.
      const boy = kutu.getSize(new THREE.Vector3()).length() * Math.max(1, alan.clientHeight / alan.clientWidth)
      await world.camera.controls.setLookAt(merkez.x + boy * 0.6, merkez.y + boy * 0.5, merkez.z + boy * 0.7, merkez.x, merkez.y, merkez.z, false)
      await fragments.core.update(true)
      if (iptal) return
      sahne.current = { fragments, modeller: acilan }
      setDurum('hazir')

      // Sürükleme tıklama sayılmaz.
      let basilan = { x: 0, y: 0 }
      const tuval = world.renderer.three.domElement
      tuval.addEventListener('pointerdown', (e) => (basilan = { x: e.clientX, y: e.clientY }))
      tuval.addEventListener('click', async (e) => {
        if (Math.hypot(e.clientX - basilan.x, e.clientY - basilan.y) > 4) return
        const isinlar = await Promise.all(
          [...acilan.values()].map(async (model) => ({
            model,
            sonuc: await model.raycast({ camera: world.camera.three, mouse: new THREE.Vector2(e.clientX, e.clientY), dom: tuval }),
          })),
        )
        const enYakin = isinlar.filter((i) => i.sonuc).toSorted((a, b) => a.sonuc!.distance - b.sonuc!.distance)[0]
        const [guid] = enYakin ? await enYakin.model.getGuidsByLocalIds([enYakin.sonuc!.localId]) : [null]
        secimBildir.current(guid ?? null)
      })
    }

    kur().catch((e) => {
      console.error(e)
      if (!iptal) setDurum(e instanceof Error ? e.message : 'Model açılamadı.')
    })
    return () => {
      iptal = true
      sahne.current = null
      components.dispose()
    }
  }, [kimlikler])

  // Boya ve görünürlük; seçim değişince yeniden uygulanır.
  useEffect(() => {
    const s = sahne.current
    if (durum !== 'hazir' || !s) return
    let iptal = false
    ;(async () => {
      for (const { revizyonId, yalniz, boyalar } of modeller) {
        const model = s.modeller.get(revizyonId)
        if (!model) continue
        const yerel = async (guidler: string[]) => (await model.getLocalIdsByGuids(guidler)).filter((id) => id !== null)
        await model.resetHighlight()
        if (yalniz) {
          await model.setVisible(undefined, false)
          if (yalniz.length) await model.setVisible(await yerel(yalniz), true)
        }
        const gruplar = new Map<string, { boya: Boya; guidler: string[] }>()
        for (const [guid, boya] of Object.entries(boyalar)) {
          const anahtar = `${boya.renk}|${boya.opaklik ?? 1}`
          if (!gruplar.has(anahtar)) gruplar.set(anahtar, { boya, guidler: [] })
          gruplar.get(anahtar)!.guidler.push(guid)
        }
        for (const { boya, guidler } of gruplar.values()) {
          if (iptal) return
          const idler = await yerel(guidler)
          if (idler.length) await model.highlight(idler, malzeme(boya))
        }
        if (secili) {
          const idler = await yerel([secili])
          if (idler.length) await model.highlight(idler, malzeme(SECIM))
        }
      }
      if (!iptal) await s.fragments.core.update(true)
    })().catch(console.error)
    return () => {
      iptal = true
    }
  }, [durum, modeller, secili])

  return (
    <div style={{ position: 'relative', height: yukseklik, borderRadius: 12, overflow: 'hidden', border: '1px solid var(--hk-line)' }}>
      <div ref={kap} style={{ position: 'absolute', inset: 0 }} role="img" aria-label="Modelin 3B görünümü" />
      {durum !== 'hazir' && (
        <Center style={{ position: 'absolute', inset: 0, background: 'var(--hk-cream)' }}>
          {durum === 'yukleniyor' ? (
            <Stack align="center" gap="xs">
              <Loader />
              <Text size="sm" c="dimmed">
                Model açılıyor…
              </Text>
            </Stack>
          ) : (
            <Alert color="red" title="Model gösterilemedi">
              {durum}
            </Alert>
          )}
        </Center>
      )}
    </div>
  )
}
