import react from '@vitejs/plugin-react'
import { readFileSync } from 'node:fs'
import { defineConfig, type Plugin } from 'vite'

/**
 * IFC çözümleyicisi wasm dosyasını adını değiştirmeden sabit bir yoldan ister; bu yüzden Vite'ın ürettiği karma adlı
 * dosya kullanılamaz. Dosya depoya kopyalanmaz, paketten sunulur.
 */
function webIfcWasm(): Plugin {
  const yol = 'web-ifc/web-ifc.wasm'
  const oku = () => readFileSync(new URL('node_modules/web-ifc/web-ifc.wasm', import.meta.url))
  return {
    name: 'web-ifc-wasm',
    configureServer(server) {
      server.middlewares.use(`/${yol}`, (_istek, yanit) => {
        yanit.setHeader('Content-Type', 'application/wasm')
        yanit.end(oku())
      })
    },
    generateBundle() {
      this.emitFile({ type: 'asset', fileName: yol, source: oku() })
    },
  }
}

// Geliştirmede /api istekleri .NET API'sine yönlendirilir; böylece tarayıcı açısından
// aynı origin olur ve CORS ayarı gerekmez. API başka portta çalışıyorsa: API_URL=http://localhost:5230
export default defineConfig({
  plugins: [react(), webIfcWasm()],
  // Tembel yüklenen kütüphane ilk açılışta bulunursa geliştirme sunucusu sayfayı yeniden yükler.
  optimizeDeps: { include: ['@thatopen/components', 'three'] },
  server: {
    port: Number(process.env.WEB_PORT ?? 5173),
    proxy: {
      '/api': process.env.API_URL ?? 'http://localhost:5229',
    },
  },
})
