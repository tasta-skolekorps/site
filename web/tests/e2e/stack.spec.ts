import { expect, test } from '@playwright/test';

test('page loads and calls the API cross-origin', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByTestId('api')).toHaveText(
    process.env.SPIKE_FAIL ? 'deliberate failure' : 'azurite ok',
  );
});
