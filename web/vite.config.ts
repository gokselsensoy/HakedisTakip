import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Geliştirmede /api istekleri .NET API'sine yönlendirilir; böylece tarayıcı açısından
// aynı origin olur ve CORS ayarı gerekmez. API başka portta çalışıyorsa: API_URL=http://localhost:5229
export default defineConfig({
  plugins: [react()],
  server: {
    port: Number(process.env.WEB_PORT ?? 5173),
    proxy: {
      '/api': process.env.API_URL ?? 'http://localhost:5219',
    },
  },
})
