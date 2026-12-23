import { expect, test, type Page } from '@playwright/test';

// SPIKE #36: reports what each browser does with a __Host- Secure cookie.
const apiUrl = process.env.E2E_API_URL!;

async function login(page: Page, base: string) {
  await page.evaluate(async (base) => {
    await fetch(`${base}/api/spike/login`, {
      method: 'POST',
      credentials: 'include',
      headers: { 'X-Requested-With': 'tsk-site' },
    });
  }, base);
}

async function me(page: Page, base: string): Promise<boolean> {
  return page.evaluate(async (base) => {
    const response = await fetch(`${base}/api/spike/me`, {
      credentials: 'include',
    });
    return response.json() as Promise<boolean>;
  }, base);
}

test('cookie cross-origin', async ({ page, context, browser }, testInfo) => {
  await page.goto('/');
  await login(page, apiUrl);
  const sent = await me(page, apiUrl);
  const stored = (await context.cookies()).map((c) => c.name);

  const restored = await browser.newContext({
    ...testInfo.project.use,
    storageState: await context.storageState(),
  });
  const second = await restored.newPage();
  await second.goto('/');
  const sentAfterRestore = await me(second, apiUrl);
  await restored.close();

  console.log(
    `COOKIE ${testInfo.project.name}: stored=${stored} sent=${sent} afterStorageState=${sentAfterRestore}`,
  );
  expect(sent).toBe(true);
  expect(sentAfterRestore).toBe(true);
});

test('cookie in the request fixture', async ({ request }, testInfo) => {
  await request.post(`${apiUrl}/api/spike/login`);
  const sent = await (await request.get(`${apiUrl}/api/spike/me`)).json();

  console.log(`COOKIE ${testInfo.project.name} request fixture: sent=${sent}`);
  expect(sent).toBe(true);
});
