import { defineConfig, devices } from '@playwright/test';

/**
 * End-to-end tests run against a running stack:
 *   local: dotnet run --project src/TaskManager.AppHost   (web on http://localhost:4200)
 *   other: E2E_BASE_URL=https://<staging SPA> npm test
 * PLAYWRIGHT_CHROMIUM_PATH lets a machine reuse a preinstalled Chromium instead of `npx playwright install`.
 */
const executablePath = process.env['PLAYWRIGHT_CHROMIUM_PATH'];

export default defineConfig({
  testDir: '.',
  testMatch: '**/*.spec.ts',
  reporter: [['list']],
  use: {
    baseURL: process.env['E2E_BASE_URL'] ?? 'http://localhost:4200',
    trace: 'off',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'], launchOptions: executablePath ? { executablePath } : {} },
    },
  ],
});
