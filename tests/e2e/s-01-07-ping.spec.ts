import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

test.describe('S-01-07 end-to-end ping', () => {
  test('home page shows the API status from the running API', async ({ page }) => {
    await page.goto('/');

    await expect(page.getByTestId('api-status-ok')).toContainText('API status: ok');
  });

  // Colour contrast needs a real browser; jsdom unit tests cannot check it (S-01-03 review).
  for (const colorScheme of ['light', 'dark'] as const) {
    test(`shell has no serious or critical accessibility violations (${colorScheme})`, async ({ page }) => {
      await page.emulateMedia({ colorScheme });
      await page.goto('/');
      await expect(page.getByTestId('api-status-ok')).toBeVisible();

      const results = await new AxeBuilder({ page }).analyze();

      const blocking = results.violations.filter((v) => v.impact === 'serious' || v.impact === 'critical');
      expect(blocking.map((v) => `${v.id}: ${v.help}`)).toEqual([]);
    });
  }
});
