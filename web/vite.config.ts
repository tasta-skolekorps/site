import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// Set by the Aspire AppHost through WithReference(api).
const apiUrl = process.env.API_HTTPS ?? process.env.API_HTTP;

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: apiUrl
      ? { '/api': { target: apiUrl, changeOrigin: true } }
      : undefined,
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/setupTests.ts',
  },
});
