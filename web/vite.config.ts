import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Geliştirmede /api istekleri .NET API'sine yönlendirilir; böylece tarayıcı açısından
// aynı origin olur ve CORS ayarı gerekmez.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5219',
    },
  },
})
