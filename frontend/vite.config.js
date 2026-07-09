import { fileURLToPath, URL } from 'node:url'

import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import tailwindcss from '@tailwindcss/vite'
import vueDevTools from 'vite-plugin-vue-devtools'

// https://vite.dev/config/
export default defineConfig({
  // Relative asset URLs so the built SPA works both at the site root and when
  // embedded by the NetAgentDevUI NuGet middleware under an arbitrary path
  // prefix (asset paths resolve via the server-injected <base href>).
  base: './',
  plugins: [
    vue(),
    tailwindcss(),
    vueDevTools(),
  ],
  server: {
    host: 'localhost',
    port: 5173,
    strictPort: true,
    open: false
  },
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url))
    },
  },
})