import { expect, test } from '@playwright/test';
import { expectNoSeriousViolations } from './pages/axe.ts';
import { expectNoHorizontalScroll, heading } from './pages/shell.ts';
import { apiUrl } from './stack.ts';

const pages = [
  { path: '/', title: 'Tasta skolekorps' },
  { path: '/logg-inn', title: 'Logg inn' },
];

for (const { path, title } of pages) {
  test(`${path} is accessible and fits a narrow screen`, async ({ page }) => {
    await page.goto(path);
    await expect(heading(page, title)).toBeVisible();
    await expectNoSeriousViolations(page);

    await page.setViewportSize({ width: 360, height: 740 });
    await expectNoHorizontalScroll(page);
  });
}

test('front page works while the API is unavailable', async ({ page }) => {
  await page.route(`${apiUrl}/**`, (route) => route.abort());
  await page.goto('/');

  await expect(heading(page, 'Tasta skolekorps')).toBeVisible();
  const alert = page.getByRole('alert');
  await expect(alert).toContainText(
    'Vi får ikke kontakt med serveren. Innlogging virker ikke nå.',
  );

  await page.unroute(`${apiUrl}/**`);
  await alert.getByRole('button', { name: 'Prøv igjen' }).click();
  await expect(alert).toBeHidden();
});
