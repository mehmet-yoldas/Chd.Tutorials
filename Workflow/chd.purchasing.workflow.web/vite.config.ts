import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const webRoot = path.dirname(fileURLToPath(import.meta.url))
const designerSrc = path.resolve(webRoot, '../../../library-core/Chd.Tutorials/chd-workflow-react/src/index.ts')

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      'qp-workflow-react': designerSrc,
    },
  },
  server: {
    port: 3339,
    strictPort: true,
    fs: {
      allow: [path.resolve(webRoot, '../../../library-core/Chd.Tutorials/chd-workflow-react'), webRoot],
    },
    proxy: {
      '/api': {
        target: 'http://localhost:3338',
        changeOrigin: true
      }
    }
  }
})
