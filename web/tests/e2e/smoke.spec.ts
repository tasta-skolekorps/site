import { expect, test } from '@playwright/test';

// Also runs against production: read only, and it must not submit anything.
test('front page and login page load', { tag: '@smoke' }, async ({ page }) => {
  await page.goto('/');
  await expect(
    page.getByRole('heading', { level: 1, name: 'Tasta skolekorps' }),
  ).toBeVisible();

  await page.goto('/logg-inn');
  await expect(
    page.getByRole('heading', { level: 1, name: 'Logg inn' }),
  ).toBeVisible();
  await expect(page.getByLabel('Passord')).toBeVisible();
});
