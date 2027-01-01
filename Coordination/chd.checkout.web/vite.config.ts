import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3371,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:3370',
        changeOrigin: true
      }
    }
  }
})
