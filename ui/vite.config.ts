// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
import react from '@vitejs/plugin-react'
import {defineConfig} from 'vite'

// The build goes straight into the WPF app, which serves it from https://app.devsweep/.
export default defineConfig({
  plugins: [react()],
  base: './',
  build: {
    outDir: '../src/DevSweep.App/wwwroot',
    emptyOutDir: true,
    chunkSizeWarningLimit: 2000,
  },
})
