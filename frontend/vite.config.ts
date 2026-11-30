/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The .NET API runs on https://localhost:5001 with the ASP.NET dev certificate.
// Proxying keeps the browser on one origin, so the auth cookie needs no CORS.
const api = { target: 'https://localhost:5001', changeOrigin: false, secure: false }

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': api,
      '/auth': api,
      '/r': api,
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test-setup.ts'],
  },
})
