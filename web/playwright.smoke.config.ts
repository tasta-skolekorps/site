import { defineConfig, devices } from '@playwright/test';

// Read-only checks against a deployed site. No local stack is started.
const baseURL = process.env.SMOKE_BASE_URL;
if (!baseURL) {
  throw new Error('Set SMOKE_BASE_URL to the address of the site to check.');
}

export default defineConfig({
  testDir: 'tests/e2e',
  grep: /@smoke/,
  forbidOnly: !!process.env.CI,
  retries: 2,
  reporter: 'list',
  use: { baseURL },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
