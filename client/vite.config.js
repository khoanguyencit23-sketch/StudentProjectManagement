import { cwd } from 'node:process'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// The browser calls /api on the Vite origin during local development.
// Vite forwards those requests to the ASP.NET Core API so they do not
// accidentally return 404 from the frontend dev server.
export default defineConfig(({ mode }) => {
    const env = loadEnv(mode, cwd(), '')
    const apiTarget = env.VITE_DEV_API_PROXY_TARGET || 'https://localhost:7180'

    return {
        plugins: [react()],
        server: {
            proxy: {
                '/api': {
                    target: apiTarget,
                    changeOrigin: true,
                    // This only affects the local Node-to-API development proxy.
                    // The browser talks to Vite over its own localhost origin.
                    secure: false,
                },
            },
        },
    }
})
