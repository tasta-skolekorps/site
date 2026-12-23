import { mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { defineConfig, devices } from '@playwright/test';

const https = !!process.env.E2E_HTTPS;
const scheme = https ? 'https' : 'http';
const apiUrl = `${scheme}://localhost:5199`;
const webUrl = `${scheme}://localhost:4173`;
const cert = fileURLToPath(new URL('.certs/dev.pem', import.meta.url));
const key = fileURLToPath(new URL('.certs/dev.key', import.meta.url));
const azurite = 'mcr.microsoft.com/azure-storage/azurite:3.38.0';

process.env.E2E_API_URL = apiUrl;
if (https) mkdirSync(new URL('.certs', import.meta.url), { recursive: true });

export default defineConfig({
  testDir: 'tests/e2e',
  forbidOnly: !!process.env.CI,
  retries: 0, // SPIKE #36: the pass criterion is 10 runs without retries.
  reporter: [
    ['list'],
    ['html', { open: 'never' }],
    ['./tests/e2e/azurite-cleanup.ts'],
  ],
  use: {
    baseURL: webUrl,
    ignoreHTTPSErrors: https,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'webkit', use: { ...devices['Desktop Safari'] } },
  ],
  webServer: [
    // CI provides Azurite as a service container.
    ...(process.env.CI
      ? []
      : [
          {
            name: 'Azurite',
            command: `docker run --rm --name tsk-e2e-azurite -p 127.0.0.1:10000-10002:10000-10002 ${azurite}`,
            url: 'http://127.0.0.1:10002/devstoreaccount1',
            reuseExistingServer: true,
            timeout: 120_000,
          },
        ]),
    {
      name: 'API',
      command: [
        ...(https
          ? [
              `dotnet dev-certs https --export-path "${cert}" --format PEM --no-password`,
            ]
          : []),
        'dotnet run --project ../api/src/Tsk.Site.Api --no-launch-profile',
      ].join(' && '),
      url: `${apiUrl}/health`,
      ignoreHTTPSErrors: https,
      stdout: 'pipe' as const,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Testing',
        ASPNETCORE_URLS: apiUrl,
        Frontend__Origins: webUrl,
        // Leave no build servers behind.
        MSBUILDDISABLENODEREUSE: '1',
        UseSharedCompilation: 'false',
        ...(https
          ? {
              Kestrel__Certificates__Default__Path: cert,
              Kestrel__Certificates__Default__KeyPath: key,
            }
          : {}),
      },
    },
    {
      name: 'Web',
      command: 'npm run build && npm run preview -- --port 4173 --strictPort',
      url: webUrl,
      ignoreHTTPSErrors: https,
      timeout: 120_000,
      env: {
        VITE_API_BASE_URL: apiUrl,
        API_HTTP: apiUrl, // Preview proxies /api too, for the same-origin comparison.
        ...(https ? { E2E_TLS_CERT: cert, E2E_TLS_KEY: key } : {}),
      },
    },
  ],
});
