import { defineConfig, devices } from '@playwright/test';

// SPIKE #36: option 2, removed before merge.
export default defineConfig({
  testDir: 'tests/e2e',
  testMatch: 'stack.spec.ts',
  retries: 0,
  reporter: 'list',
  use: { baseURL: process.env.E2E_WEB_URL, trace: 'retain-on-failure' },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'webkit', use: { ...devices['Desktop Safari'] } },
  ],
  webServer: {
    name: 'AppHost',
    command: 'dotnet run --project tests/e2e-aspire',
    wait: { stdout: /E2E web=(?<e2e_web_url>\S+) api=(?<e2e_api_url>\S+)/ },
    stdout: 'pipe',
    gracefulShutdown: { signal: 'SIGTERM', timeout: 60_000 },
    timeout: 300_000,
  },
});
