import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3363,
    strictPort: true,
    proxy: {
      '/api': {
        target: process.env.VITE_OFFICE_API_URL ?? 'http://localhost:3366',
        changeOrigin: true
      }
    }
  }
})
