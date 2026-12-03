import { spawn, type ChildProcessWithoutNullStreams } from 'node:child_process';

import { expect, test } from '../fixtures/index.js';
import { fillFieldByLabel } from '../helpers/fluent-fields.js';
import { CounterPage } from '../page-objects/counter.page.js';
import { SettingsPage } from '../page-objects/settings.page.js';

const LEVEL3_BASE_URL = process.env.FC_E2E_LEVEL3_BASE_URL ?? 'http://127.0.0.1:5081';
const SERVER_READY_TIMEOUT_MS = 120_000;

let server: ChildProcessWithoutNullStreams | undefined;
let serverOutput = '';

test.describe('Story 6.2: Level 3 field-slot overrides', () => {
  test.skip(({ browserName }) => browserName !== 'chromium', 'Dedicated host coverage runs once in Chromium.');
  test.use({ baseURL: LEVEL3_BASE_URL });

  test.beforeAll(async () => {
    if (process.env.FC_E2E_LEVEL3_BASE_URL) {
      return;
    }

    serverOutput = '';
    server = spawn(
      'dotnet',
      [
        'run',
        '--project',
        '../../samples/Counter/Counter.Web/Counter.Web.csproj',
        '--configuration',
        'Release',
        '--no-build',
        '--no-launch-profile',
        '--urls',
        LEVEL3_BASE_URL,
      ],
      {
        cwd: new URL('..', import.meta.url),
        env: {
          ...process.env,
          ASPNETCORE_ENVIRONMENT: 'Test',
          Hexalith__FrontComposer__Specimens__Enabled: '',
          Hexalith__FrontComposer__StubCommandService__ConfirmDelayMs: '200',
        },
      },
    );
    server.stdout.on('data', appendServerOutput);
    server.stderr.on('data', appendServerOutput);

    try {
      await waitForServerReady(LEVEL3_BASE_URL);
    } catch (error) {
      server.kill('SIGTERM');
      throw error;
    }
  });

  test.afterAll(async () => {
    if (!server) {
      return;
    }

    server.kill('SIGTERM');
    await new Promise<void>((resolve) => {
      server?.once('exit', () => resolve());
      setTimeout(resolve, 5_000).unref();
    });
    server = undefined;
  });

  test('registered count slot preserves adjacent fields and delegates at explicit compact density', async ({ page }) => {
    await page.setViewportSize({ width: 1920, height: 1080 });
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await expect(new CounterPage(page).heading).toBeVisible();

    const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
    await expect(form).toBeVisible();
    await fillFieldByLabel(form, 'Amount', '2');
    await fillFieldByLabel(form, 'Note', 'Story 6.2 Level 3 slot e2e');
    await form.getByRole('button', { name: 'Batch Increment' }).click();

    await expect(page.locator('[data-testid="fc-lifecycle-batch-increment"]')).toHaveAttribute(
      'data-lifecycle-state',
      'confirmed',
    );

    const projectionTab = page.getByRole('tab', { name: 'Projection', exact: true });
    await projectionTab.click();
    await expect(projectionTab).toHaveAttribute('aria-selected', 'true');

    const slot = page.locator('.counter-count-slot');
    await expect(slot).toHaveCount(1);
    await expect(slot.getByText('Count')).toBeVisible();
    const badge = slot.locator('.counter-count-slot__value');
    await expect(badge).toBeVisible();
    await expect(badge).toHaveText('2');
    await expect(slot).toHaveAccessibleName('Count 2');

    await expect(page.getByText('counter-1')).toBeVisible();
    await expect(page.getByLabel(/Last changed for counter-1/u)).toBeVisible();

    const settings = new SettingsPage(page);
    await settings.openViaButton();
    await settings.selectDensity('Comfortable');
    await expect.poll(() => settings.appliedDensity()).toBe('comfortable');
    await settings.selectDensity('Compact');
    await expect.poll(() => settings.appliedDensity()).toBe('compact');
    await page.getByTestId('fc-settings-done').click();

    const countField = page.getByLabel('Count for counter-1', { exact: true });
    await expect(slot).toHaveCount(0);
    await expect(countField).toHaveText('2');
    await expect(page.getByLabel(/Last changed for counter-1/u)).toBeVisible();
  });
});

const waitForServerReady = async (baseUrl: string): Promise<void> => {
  const deadline = Date.now() + SERVER_READY_TIMEOUT_MS;
  let lastError: unknown;

  while (Date.now() < deadline) {
    if (server?.exitCode !== null) {
      throw new Error(
        `Counter Level 3 host exited before it became ready with code ${server?.exitCode}.\n${serverOutput}`,
      );
    }

    try {
      const response = await fetch(baseUrl);
      if (response.ok) {
        return;
      }
    } catch (error) {
      lastError = error;
    }

    await new Promise((resolve) => setTimeout(resolve, 500));
  }

  throw new Error(
    `Counter Level 3 host did not become ready at ${baseUrl}. Last error: ${String(lastError)}\n${serverOutput}`,
  );
};

const appendServerOutput = (chunk: Buffer): void => {
  serverOutput = `${serverOutput}${chunk.toString('utf8')}`.slice(-8_000);
};
