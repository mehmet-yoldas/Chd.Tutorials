import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3357,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:3356',
        changeOrigin: true
      }
    }
  }
})
