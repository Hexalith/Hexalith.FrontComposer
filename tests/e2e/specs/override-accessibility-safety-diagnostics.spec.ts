import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';

import { expect, test } from '../fixtures/index.js';
import { fillFieldByLabel } from '../helpers/fluent-fields.js';
import { expectFocusVisible, expectSurfaceContrast } from '../helpers/responsive-accessibility.js';
import { spawnOwnedProcess, stopOwnedProcess, waitForOwnedServer, type OwnedProcess } from '../helpers/owned-process.js';
import { CounterPage } from '../page-objects/counter.page.js';

const externalDevelopmentUrl = process.env.FC_E2E_STORY_6_4_DEVELOPMENT_BASE_URL;
const externalNonDevelopmentUrl = process.env.FC_E2E_STORY_6_4_NON_DEVELOPMENT_BASE_URL;
const externalFaultUrl = process.env.FC_E2E_STORY_6_4_FAULT_BASE_URL;
const externalFixturesConfigured = Boolean(externalDevelopmentUrl && externalNonDevelopmentUrl && externalFaultUrl);
const SERVER_READY_TIMEOUT_MS = 120_000;
const DOTNET_BUILD_TIMEOUT_MS = 240_000;
const COUNTER_PROJECT_DIRECTORY = new URL('../../../samples/Counter/Counter.Web/', import.meta.url);
const COUNTER_DEBUG_ASSEMBLY = fileURLToPath(new URL('bin/Debug/net11.0/Counter.Web.dll', COUNTER_PROJECT_DIRECTORY));

const ownedProcesses: OwnedProcess[] = [];
let developmentBaseUrl: string;
let nonDevelopmentBaseUrl: string;
let faultBaseUrl: string;
type CounterFixture = 'contract-mismatch' | 'render-fault' | 'invalid-view';

test.describe('Story 6.4: override accessibility safety diagnostics', () => {
  test.skip(({ browserName }) => browserName !== 'chromium', 'Dedicated host coverage runs once in Chromium.');
  test.describe.configure({ mode: 'serial' });

  // Build once outside the assertion tests. Register ownership and cleanup before any startup await.
  test.afterAll(async () => {
    await Promise.all(ownedProcesses.map(stopOwnedProcess));
  });

  test.beforeAll(async () => {
    const buildBudget = externalFixturesConfigured ? 0 : 2 * DOTNET_BUILD_TIMEOUT_MS;
    test.setTimeout(buildBudget + SERVER_READY_TIMEOUT_MS);
    if (!externalFixturesConfigured) {
      await buildDebugCounter(true);
      await buildDebugCounter(false);
    }
    const deadline = Date.now() + SERVER_READY_TIMEOUT_MS - 10_000;
    [developmentBaseUrl, nonDevelopmentBaseUrl, faultBaseUrl] = await Promise.all([
      externalDevelopmentUrl || startCounterHost('Development', deadline, 'contract-mismatch'),
      externalNonDevelopmentUrl || startCounterHost('Test', deadline, 'contract-mismatch'),
      externalFaultUrl || startCounterHost('Development', deadline, 'render-fault'),
    ]);
  });

  test('development debug host renders sanitized contract mismatch diagnostics through the panel', async ({ page }) => {
    await page.goto(new URL('/counter', developmentBaseUrl).href);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const panel = page.locator('[data-fc-diagnostic="HFC1041"]');
    await expect(panel).toBeVisible();
    await expect(panel).toHaveAttribute('role', 'alert');
    await expect(panel).toHaveAttribute('data-fc-customization-level', 'Level3');
    await expect(panel).toHaveAttribute('data-fc-projection', 'Counter.Domain.CounterProjection');
    await expect(panel).toHaveAttribute('data-fc-component', 'Counter.Web.Components.Slots.CounterCountSlot');
    await expect(panel).toHaveAttribute('data-fc-role', '<any>');
    await expect(panel).toHaveAttribute('data-fc-field', 'Count');
    await expect(panel).toContainText('A customization contract mismatch was rejected during startup hydration.');
    await expect(panel).toContainText('installed contract version 1.0.0');
    await expect(panel).toContainText('declared contract version 2.0.0');
    await expect(panel).toContainText('MajorMismatch');
    await expect(panel).toContainText('The descriptor is skipped, so the generated framework path remains available.');
    await expect(panel.getByRole('link', { name: 'Diagnostic documentation' })).toHaveAttribute(
      'href',
      'https://hexalith.github.io/FrontComposer/diagnostics/HFC1041',
    );
  });

  test('developer controls receive their component scoped styles', async ({ page }) => {
    await page.goto(new URL('/counter/counter-projection', developmentBaseUrl).href);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const toggle = page.getByRole('button', { name: 'Toggle developer overlay (Ctrl+Shift+D)', exact: true });
    await toggle.focus();
    await expect(toggle).toHaveCSS('outline-offset', '2px');
    await toggle.click();

    const annotation = page.getByRole('button', { name: 'CounterFullViewReplacement Level4', exact: true });
    await expect(annotation).toHaveCSS('outline-style', 'dotted');
    await expect(annotation).toHaveCSS('z-index', '20');
    await annotation.click();

    const drawer = page.getByRole('complementary', { name: 'FrontComposer developer details' });
    await drawer.locator('.fc-devmode-copy-button').click();
    await expect(drawer.locator('.fc-devmode-source')).toHaveCSS('resize', 'vertical');
  });

  test('developer toggle preserves icon, border, and keyboard focus in forced colors with reduced motion', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active', reducedMotion: 'no-preference' });
    await page.goto(new URL('/counter/counter-projection', developmentBaseUrl).href);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const toggle = page.getByRole('button', { name: 'Toggle developer overlay (Ctrl+Shift+D)', exact: true });
    const buttonText = await toggle.evaluate(element => getComputedStyle(element).color);
    await expect(toggle).toHaveCSS('border-top-color', buttonText);

    await page.getByTitle('Change theme').first().focus();
    await page.keyboard.press('Tab');
    await expectFocusVisible(toggle);

    const icon = toggle.locator('svg path');
    await expect(icon).toBeVisible();
    await expect(icon).toHaveCSS('fill', buttonText);
    await expectSurfaceContrast(toggle, 'icon');
    await expectSurfaceContrast(toggle, 'border');
    await expectSurfaceContrast(toggle, 'focus');

    await page.addStyleTag({
      content: '.fc-devmode-toggle { animation-name: motion-control; transition-property: opacity; }',
    });
    await expect(toggle).toHaveCSS('animation-name', 'motion-control');
    await expect(toggle).toHaveCSS('transition-property', 'opacity');

    await page.emulateMedia({ forcedColors: 'active', reducedMotion: 'reduce' });
    await expect(toggle).toHaveCSS('animation-name', 'none');
    await expect(toggle).toHaveCSS('transition-property', 'none');
  });

  test('non-development debug host suppresses the mismatch panel even when a rejection is recorded', async ({ page }) => {
    await page.goto(new URL('/counter', nonDevelopmentBaseUrl).href);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    await expect(new CounterPage(page).heading).toBeVisible();
    await expect(page.locator('[data-fc-diagnostic="HFC1041"]')).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Diagnostic documentation' })).toHaveCount(0);
  });

  test('an override render fault leaves the lower-level view and Counter controls usable', async ({ page }) => {
    await page.goto(new URL('/counter', faultBaseUrl).href);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
    await fillFieldByLabel(form, 'Amount', '2');
    await fillFieldByLabel(form, 'Note', 'Counter replacement fault fixture');
    const submit = form.getByRole('button', { name: 'Batch Increment' });
    await submit.click();
    await expect(page.locator('[data-testid="fc-lifecycle-batch-increment"]')).toHaveAttribute(
      'data-lifecycle-state', 'confirmed',
    );

    await page.getByRole('tab', { name: 'Projection', exact: true }).click();
    const grid = page.locator('[data-fc-datagrid]');
    const fault = grid.locator('[data-fc-diagnostic="HFC2121"]');
    await expect(fault).toBeVisible();
    await expect(fault).toHaveAttribute('data-fc-customization-level', 'Level4');
    await expect(fault).not.toContainText('Intentional Counter override fixture fault.');
    const template = grid.locator('.counter-card-template');
    const cards = template.locator('.counter-cards');
    const card = cards.getByRole('article');
    const cardContent = card.locator('.counter-card-content');
    await expect(cards).toBeVisible();
    await expect(card.getByText('counter-1', { exact: true })).toBeVisible();
    await expect(card).toHaveAccessibleName('counter-1');
    await expect(grid.locator(
      ':is(.counter-card-template, .counter-cards, .counter-cards > [role="article"], .counter-card-content)[style]',
    )).toHaveCount(0);
    await expect(template).toHaveCSS('display', 'flex');
    await expect(template).toHaveCSS('row-gap', '12px');
    await expect(cards).toHaveCSS('display', 'grid');
    await expect(cards).toHaveCSS('gap', '12px');
    const gridTrack = await cards.evaluate(element => {
      const componentStyles = Array.from(document.styleSheets).find(
        sheet => sheet.href?.endsWith('/Counter.Web.styles.css'),
      );
      return Array.from(componentStyles?.cssRules ?? []).find(
        (rule): rule is CSSStyleRule =>
          rule instanceof CSSStyleRule && element.matches(rule.selectorText) && Boolean(rule.style.gridTemplateColumns),
      )?.style.gridTemplateColumns;
    });
    expect(gridTrack).toBe('repeat(auto-fill, minmax(220px, 1fr))');
    await expect(card).toHaveCSS('padding', '16px');
    await expect(cardContent).toHaveCSS('display', 'flex');
    await expect(cardContent).toHaveCSS('flex-direction', 'column');
    await expect(cardContent).toHaveCSS('row-gap', '6px');
    await expect(grid.locator('.counter-count-slot__value')).toHaveText('2');

    await page.getByRole('tab', { name: 'Overview', exact: true }).click();
    await fillFieldByLabel(form, 'Amount', '2');
    await fillFieldByLabel(form, 'Note', 'Counter command after the render fault');
    await submit.click();
    await page.getByRole('tab', { name: 'Projection', exact: true }).click();
    await expect(grid.locator('.counter-count-slot__value')).toHaveText('4');
  });

  test('startup rejects an invalid replacement and keeps the Counter view usable', async ({ page }) => {
    test.skip(externalFixturesConfigured, 'Startup diagnostics require an owned Counter host.');
    test.setTimeout(SERVER_READY_TIMEOUT_MS);
    const deadline = Date.now() + SERVER_READY_TIMEOUT_MS - 10_000;
    const host = spawnCounterHost('Development', 'invalid-view');
    let rejectionCount = 0;
    for (const stream of [host.child.stdout, host.child.stderr]) {
      createInterface({ input: stream }).on('line', line => {
        if (line.includes('HFC1043: Invalid Level 4 view override component.')) {
          rejectionCount++;
        }
      });
    }

    const baseUrl = await waitForCounterHost(host, deadline);
    expect(rejectionCount).toBe(1);

    await page.goto(new URL('/counter', baseUrl).href);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
    await fillFieldByLabel(form, 'Amount', '2');
    await fillFieldByLabel(form, 'Note', 'Counter command after startup rejection');
    await form.getByRole('button', { name: 'Batch Increment' }).click();
    await expect(page.locator('[data-testid="fc-lifecycle-batch-increment"]')).toHaveAttribute(
      'data-lifecycle-state', 'confirmed',
    );

    await page.getByRole('tab', { name: 'Projection', exact: true }).click();
    const grid = page.locator('[data-fc-datagrid]');
    await expect(grid.locator('.counter-cards')).toBeVisible();
    await expect(grid.locator('.counter-count-slot__value')).toHaveText('2');
    await expect(grid.getByText('INVALID-VIEW-RENDERED')).toHaveCount(0);
    expect(rejectionCount).toBe(1);
  });
});

const buildDebugCounter = async (accessibilityFixture: boolean): Promise<void> => {
  const args = ['build', 'Counter.Web.csproj', '--configuration', 'Debug', '--disable-build-servers'];
  if (process.env.CI) {
    args.push('--no-restore', '-p:UseHexalithProjectReferences=false');
  }
  if (accessibilityFixture) {
    args.push('-p:DefineConstants=COUNTER_ACCESSIBILITY_WARNING_FIXTURE', '-p:WarningsNotAsErrors=HFC1050');
  }
  const build = spawnOwnedProcess(
    'dotnet',
    args,
    { cwd: COUNTER_PROJECT_DIRECTORY, env: process.env },
    DOTNET_BUILD_TIMEOUT_MS,
  );
  ownedProcesses.push(build);
  const exitCode = await new Promise<number | null>((resolve, reject) => {
    build.child.once('error', reject);
    build.child.once('close', resolve);
  });
  if (build.timedOut || exitCode !== 0) {
    throw new Error(`Counter Story 6.4 Debug build failed with code ${exitCode}, timed out: ${build.timedOut}.\n${build.output}`);
  }
  if (accessibilityFixture) {
    expect(build.output).toMatch(/UnnamedCounterButton\.cs.*warning HFC1050/);
  }
};

const startCounterHost = (
  environmentName: 'Development' | 'Test',
  deadline: number,
  fixture: CounterFixture,
): Promise<string> => waitForCounterHost(spawnCounterHost(environmentName, fixture), deadline);

const waitForCounterHost = async (host: OwnedProcess, deadline: number): Promise<string> => {
  const listeningOrigin = () => [...host.listeningOrigins][0];
  await expect.poll(listeningOrigin, { timeout: Math.max(1, deadline - Date.now()) }).toBeTruthy();
  const baseUrl = listeningOrigin();
  await waitForOwnedServer(host, baseUrl, deadline);
  return baseUrl;
};

const spawnCounterHost = (
  environmentName: 'Development' | 'Test',
  fixture: CounterFixture,
): OwnedProcess => {
  const host = spawnOwnedProcess('dotnet', [COUNTER_DEBUG_ASSEMBLY, '--urls', 'http://127.0.0.1:0'], {
    cwd: COUNTER_PROJECT_DIRECTORY,
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: environmentName,
      DOTNET_ENVIRONMENT: environmentName,
      Hexalith__FrontComposer__E2E__SeedContractMismatch: String(fixture === 'contract-mismatch'),
      Hexalith__FrontComposer__E2E__SeedOverrideRenderFault: String(fixture === 'render-fault'),
      Hexalith__FrontComposer__E2E__SeedInvalidViewOverride: String(fixture === 'invalid-view'),
      Hexalith__FrontComposer__Specimens__Enabled: '',
      Hexalith__FrontComposer__StubCommandService__ConfirmDelayMs: '200',
    },
  });
  ownedProcesses.push(host);
  return host;
};
