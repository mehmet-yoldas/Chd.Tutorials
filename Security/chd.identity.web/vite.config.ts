import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3365,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:3364',
        changeOrigin: true
      }
    }
  }
})
