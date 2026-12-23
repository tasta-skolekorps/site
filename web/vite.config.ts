import { readFileSync } from 'node:fs';
import react from '@vitejs/plugin-react';
import { configDefaults, defineConfig } from 'vitest/config';

// Set by the Playwright config when E2E runs over HTTPS.
const tls = process.env.E2E_TLS_CERT
  ? {
      cert: readFileSync(process.env.E2E_TLS_CERT),
      key: readFileSync(process.env.E2E_TLS_KEY!),
    }
  : undefined;

// Set by the Aspire AppHost through WithReference(api).
const apiUrl = process.env.API_HTTPS ?? process.env.API_HTTP;

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: apiUrl
      ? { '/api': { target: apiUrl, changeOrigin: true } }
      : undefined,
  },
  preview: { https: tls },
  test: {
    exclude: [...configDefaults.exclude, 'tests/e2e/**'],
    environment: 'jsdom',
    setupFiles: './src/setupTests.ts',
  },
});
