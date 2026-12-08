import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3349,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:3348',
        changeOrigin: true
      }
    }
  }
})
