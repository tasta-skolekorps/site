import { mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { defineConfig, devices } from '@playwright/test';
import {
  adminPassword,
  apiUrl,
  memberPassword,
  webUrl,
} from './tests/e2e/stack.ts';

const cert = fileURLToPath(new URL('.certs/dev.pem', import.meta.url));
const key = fileURLToPath(new URL('.certs/dev.key', import.meta.url));
mkdirSync(new URL('.certs', import.meta.url), { recursive: true });
// The same version as the service containers in pr.yml; Dependabot updates neither.
const azurite = 'mcr.microsoft.com/azure-storage/azurite:3.38.0';

export default defineConfig({
  testDir: 'tests/e2e',
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: [
    ['list'],
    ['html', { open: 'never' }],
    ['./tests/e2e/azurite-cleanup.ts'],
  ],
  use: {
    baseURL: webUrl,
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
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
        `dotnet dev-certs https --export-path "${cert}" --format PEM --no-password`,
        'dotnet run --project ../api/src/Tsk.Site.Api --no-launch-profile',
      ].join(' && '),
      url: `${apiUrl}/health`,
      ignoreHTTPSErrors: true,
      stdout: 'pipe' as const,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Testing',
        ASPNETCORE_URLS: apiUrl,
        Kestrel__Certificates__Default__Path: cert,
        Kestrel__Certificates__Default__KeyPath: key,
        ConnectionStrings__tables: 'UseDevelopmentStorage=true',
        ConnectionStrings__blobs: 'UseDevelopmentStorage=true',
        Auth__MemberPassword: memberPassword,
        Auth__AdminPassword: adminPassword,
        Frontend__Origins__0: webUrl,
        // Leave no build servers behind.
        MSBUILDDISABLENODEREUSE: '1',
        UseSharedCompilation: 'false',
      },
    },
    {
      name: 'Web',
      command: 'npm run build && npm run preview -- --port 4173 --strictPort',
      url: webUrl,
      ignoreHTTPSErrors: true,
      timeout: 120_000,
      env: {
        VITE_API_BASE_URL: apiUrl,
        E2E_TLS_CERT: cert,
        E2E_TLS_KEY: key,
      },
    },
  ],
});
