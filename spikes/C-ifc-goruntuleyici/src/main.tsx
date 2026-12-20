// Spike C: React içinde IFC açmak (web-ifc + @thatopen/components) ve GlobalId ↔ yerel id eşlemesi.
// Revizyon farkı ekranının provası: GlobalId listesi verilen elemanları renklendirir.
import { createRoot } from 'react-dom/client'
import { useEffect, useRef, useState } from 'react'
import * as OBC from '@thatopen/components'
import * as THREE from 'three'

type Satir = { guid: string; localId: number; sinif: string; ad: string }

// Sahte revizyon farkı: D2 değişti (sarı), S3 silindi (kırmızı). Gerçekte .NET tarafındaki diff'ten gelecek.
const FARK: Record<string, 'degisti' | 'silindi'> = { D2: 'degisti', S3: 'silindi' }
const RENK = { degisti: '#e0b000', silindi: '#c0392b' }

function Goruntuleyici() {
  const kap = useRef<HTMLDivElement>(null)
  const [satirlar, setSatirlar] = useState<Satir[]>([])
  const [durum, setDurum] = useState('Yükleniyor…')

  useEffect(() => {
    let iptal = false
    const components = new OBC.Components()
    ;(async () => {
      const t0 = performance.now()
      const world = components.get(OBC.Worlds).create<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>()
      world.scene = new OBC.SimpleScene(components)
      world.renderer = new OBC.SimpleRenderer(components, kap.current!)
      world.camera = new OBC.SimpleCamera(components)
      components.init()
      world.scene.setup()
      world.scene.three.background = new THREE.Color('#f5f3ee')
      world.camera.controls.setLookAt(12, -8, 9, 3, 2, 1.5)

      const fragments = components.get(OBC.FragmentsManager)
      fragments.init('/fragments-worker.mjs')
      world.camera.controls.addEventListener('rest', () => fragments.core.update(true))
      fragments.list.onItemSet.add(({ value: model }) => {
        model.useCamera(world.camera.three)
        world.scene.three.add(model.object)
        fragments.core.update(true)
      })

      const loader = components.get(OBC.IfcLoader)
      await loader.setup({ autoSetWasm: false, wasm: { path: '/web-ifc/', absolute: true } })
      const veri = new Uint8Array(await (await fetch('/ornek/ornek_bina_revA.ifc')).arrayBuffer())
      const model = await loader.load(veri, false, 'revA')
      const t1 = performance.now()

      // GlobalId ↔ yerel id eşlemesi
      const kategoriler = await model.getItemsOfCategories([/IFCWALL|IFCSLAB|IFCCOLUMN/])
      const liste: Satir[] = []
      for (const [sinif, idler] of Object.entries(kategoriler)) {
        const guidler = await model.getGuidsByLocalIds(idler)
        const veriler = await model.getItemsData(idler)
        idler.forEach((id, i) => {
          const ad = (veriler[i] as Record<string, { value?: unknown }>)?.Name?.value
          liste.push({ guid: guidler[i] ?? '?', localId: id, sinif, ad: String(ad ?? '') })
        })
      }
      liste.sort((a, b) => a.ad.localeCompare(b.ad))

      // Ters yön: GlobalId → yerel id, sonra renklendirme
      for (const [ad, tur] of Object.entries(FARK)) {
        const guid = liste.find((s) => s.ad === ad)?.guid
        if (!guid) continue
        const [yerel] = await model.getLocalIdsByGuids([guid])
        if (yerel != null) await model.highlight([yerel], { color: new THREE.Color(RENK[tur]), renderedFaces: 0, opacity: 1, transparent: false })
      }
      await fragments.core.update(true)
      if (!iptal) {
        setSatirlar(liste)
        setDurum(`Yüklendi: ${liste.length} eleman, ${(t1 - t0).toFixed(0)} ms`)
        ;(window as unknown as { spike: unknown }).spike = { liste, sure: t1 - t0 }
      }
    })().catch((e) => setDurum('HATA: ' + (e as Error).message))
    return () => { iptal = true; components.dispose() }
  }, [])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 420px', height: '100vh' }}>
      <div ref={kap} style={{ position: 'relative' }} />
      <div style={{ padding: 16, overflow: 'auto', fontSize: 13 }}>
        <h3 style={{ margin: '0 0 8px' }}>Spike C</h3>
        <div id="durum">{durum}</div>
        <table style={{ width: '100%', borderCollapse: 'collapse', marginTop: 12 }}>
          <thead><tr><th align="left">Ad</th><th align="left">Sınıf</th><th align="left">GlobalId</th><th>id</th><th>Fark</th></tr></thead>
          <tbody>
            {satirlar.map((s) => (
              <tr key={s.guid} style={{ borderTop: '1px solid #ddd' }}>
                <td>{s.ad}</td><td>{s.sinif}</td><td style={{ fontFamily: 'monospace' }}>{s.guid}</td><td>{s.localId}</td>
                <td style={{ color: FARK[s.ad] ? RENK[FARK[s.ad]] : undefined }}>{FARK[s.ad] ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

createRoot(document.getElementById('root')!).render(<Goruntuleyici />)
