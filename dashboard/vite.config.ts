import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    // The C# API runs on its own port
    proxy: { '/api': 'http://localhost:5080' },
  },
})
