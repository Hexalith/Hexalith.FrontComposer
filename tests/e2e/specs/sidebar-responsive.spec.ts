// ATDD RED PHASE — Story 3-2 Task 10.11 (AC4, AC5, AC7)
// These specs fail with selector timeouts until the sidebar components render their data-testid
// markers (Task 6-8) and Counter.Web boots with the framework sidebar (Task 9).

import { expect, test } from '../fixtures/index.js';
import { expectNoBlockingAxeViolations } from '../helpers/a11y.js';
import { SettingsPage, type ThemeLabel } from '../page-objects/settings.page.js';
import { ShellPage, ViewportBreakpoints } from '../page-objects/shell.page.js';

test.describe('Story 8.5: navigation rail responsive behavior @p0 @smoke', () => {
  test.beforeEach(async ({ page }) => {
    await page.addInitScript(() => {
      const marker = '__frontcomposer_e2e_sidebar_storage_cleared';
      if (window.sessionStorage.getItem(marker) !== 'true') {
        window.localStorage.clear();
        window.sessionStorage.clear();
        window.sessionStorage.setItem(marker, 'true');
      }
    });
  });

  test('resizes across tiers: labeled rail → icon-only rail → drawer-only @p0 @smoke', async ({ page, tenant }) => {
    // F17 — pulls the tenant fixture so IUserContextAccessor resolves; without it, any
    // NavigationEffects path fail-closes (AC2 scope guard) and tests would pass for the wrong reason.
    expect(tenant.tenantId).toBeTruthy();

    const shell = new ShellPage(page);
    await shell.goto();

    // --- Desktop (≥1366) — AC3 ---
    // Story 8.5: the hamburger is visible at Desktop and toggles the rail between
    // 72px labeled and 48px icon-only modes.
    await shell.resizeTo(1920);
    await expect(shell.fullNav).toBeVisible();
    await expect(shell.collapsedRail).toBeHidden();
    await expect(shell.hamburgerToggle).toBeVisible();
    await expect(page.getByTestId('fc-account-menu')).toBeVisible();

    // --- CompactDesktop (1024–1365) — AC4 ---
    await shell.resizeTo(1200);
    await expect(shell.collapsedRail).toBeVisible();
    await expect(shell.fullNav).toBeHidden();
    await expect(shell.hamburgerToggle).toBeVisible();
    await expect(page.getByTestId('fc-account-menu')).toBeVisible();

    // --- Tablet (768–1023) — AC5 ---
    await shell.resizeTo(900);
    await expect(shell.navigationPane).toBeHidden();
    await expect(shell.hamburgerToggle).toBeVisible();
    await expect(page.getByTestId('fc-account-menu')).toBeVisible();

    // --- Phone (<768) — AC5 ---
    await shell.resizeTo(600);
    await expect(shell.navigationPane).toBeHidden();
    await expect(shell.hamburgerToggle).toBeVisible();
    await expect(page.getByTestId('fc-account-menu')).toBeVisible();
  });

  for (const { name, width, fromDesktop } of [
    { name: 'cold phone', width: 320, fromDesktop: false },
    { name: 'cold tablet', width: 900, fromDesktop: false },
    { name: 'desktop resized to phone', width: 320, fromDesktop: true },
  ]) {
    test(`drawer keyboard navigation works on ${name} @p0`, async ({ page, tenant }) => {
      expect(tenant.tenantId).toBeTruthy();
      await page.setViewportSize({ width: fromDesktop ? 1440 : width, height: 900 });
      const shell = new ShellPage(page);
      await shell.goto();
      if (fromDesktop) {
        await expect(shell.fullNav).toBeVisible();
        await shell.resizeTo(width);
      }
      await expect(shell.navigationPane).toHaveCount(0);
      await expect(page.locator('#fc-nav, a[href="#fc-nav"]')).toHaveCount(0);

      const toggle = shell.hamburgerToggle.getByRole('button', { name: 'Toggle navigation' });
      const drawer = page.getByRole('dialog', { name: 'Primary navigation', exact: true });
      const drawerBody = page.locator('fluent-drawer[hamburger]');
      const modules = drawerBody.getByTestId(/^fc-nav-context-/u);
      const current = drawerBody.locator('[data-testid^="fc-nav-context-"][aria-current="page"]');
      const counter = drawerBody.getByTestId('fc-nav-context-Counter');
      const heading = page.getByRole('main').getByRole('heading', { level: 1 });
      const openDrawer = async () => {
        await toggle.press('Enter');
        await expect(drawer).toHaveCount(1);
        const moduleIds = await modules.evaluateAll(items => items.map(item => item.getAttribute('data-testid')));
        expect(moduleIds).toEqual([...new Set(moduleIds)]);
        await expect(counter).toHaveCount(1);
        await expect(drawerBody.getByTestId('fc-nav-context-Specimens')).toHaveCount(1);
      };

      await openDrawer();
      await expect(counter).toBeVisible();
      await counter.press('Enter');
      await expect(page).toHaveURL(/\/counter$/u);
      await expect(page.getByRole('tab', { name: 'Overview', exact: true })).toHaveAttribute('aria-selected', 'true');
      await expect(drawer).toBeHidden();
      await expect(heading).toBeFocused();

      await openDrawer();
      await expect(current).toHaveCount(1);
      await expect(counter).toHaveAttribute('aria-current', 'page');
      await drawerBody.getByTestId('fc-nav-flyout-trigger-Counter').press('Enter');
      const projection = drawerBody.getByTestId('fc-nav-flyout-projection-Counter-CounterProjection');
      await expect(projection).toBeVisible();
      await projection.press('Enter');
      await expect(page).toHaveURL(/\/counter\/counter-projection$/u);
      await expect(page.getByRole('tab', { name: 'Projection', exact: true })).toHaveAttribute('aria-selected', 'true');
      await expect(drawer).toBeHidden();
      await expect(heading).toBeFocused();

      await openDrawer();
      await expect(current).toHaveCount(1);
      await expect(counter).toHaveAttribute('aria-current', 'page');
      await page.keyboard.press('Escape');
      await expect(drawer).toBeHidden();
      await expect(toggle).toBeFocused();
    });
  }

  test('drawer keyboard navigation focuses the reused heading after clearing a query', async ({ page }) => {
    await page.setViewportSize({ width: 900, height: 900 });
    const shell = new ShellPage(page);
    await page.goto('/counter?filter=active');
    await shell.shellRoot.waitFor();
    const heading = page.getByRole('main').getByRole('heading', { level: 1 });
    await expect(heading).toBeFocused();
    await shell.hamburgerToggle.getByRole('button').press('Enter');
    const drawer = page.getByRole('dialog', { name: 'Primary navigation' });
    await expect(drawer).toBeVisible();
    await page.locator('fluent-drawer[hamburger]').getByTestId('fc-nav-context-Counter').press('Enter');
    await expect(page).toHaveURL(/\/counter$/u);
    await expect(drawer).toBeHidden();
    await expect(heading).toBeFocused();
  });

  for (const width of [1024, 1440]) {
    test(`drawer keyboard navigation follows a constrained layout at viewport ${width}`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      const shell = new ShellPage(page);
      await shell.goto();
      await expect(shell.navigationPane).toBeVisible();
      const constraint = await page.addStyleTag({ content: '.fc-shell-root { max-width: 960px; }' });
      await expect(shell.navigationPane).toHaveCount(0);
      await expect(page.locator('a[href="#fc-nav"]')).toHaveCount(0);
      await shell.hamburgerToggle.getByRole('button').press('Enter');
      const drawer = page.getByRole('dialog', { name: 'Primary navigation' });
      await expect(drawer).toBeVisible();
      const counter = page.getByTestId('fc-nav-context-Counter');
      await expect(counter).toHaveCount(1);
      await expect(counter).toHaveText(/Counter/u);
      await counter.press('Enter');
      await expect(drawer).toBeHidden();
      await expect(page.getByRole('main').getByRole('heading', { level: 1 })).toBeFocused();
      await constraint.evaluate(element => { element.parentNode?.removeChild(element); });
      await expect(shell.navigationPane).toBeVisible();
      await expect(counter).toHaveCount(1);
    });
  }

  // F11 — boundary coverage. Catches off-by-one in `matchMedia` queries (e.g., `(min-width: 1366px)`
  // vs `(min-width: 1367px)`). The interior-width test above can't see this class of bug.
  const boundaryCases = [
    { width: ViewportBreakpoints.desktopMin, tier: 'Desktop', expectFull: true, expectRail: false, expectHamburger: true },
    { width: ViewportBreakpoints.compactDesktopMax, tier: 'CompactDesktop-upper', expectFull: false, expectRail: true, expectHamburger: true },
    { width: ViewportBreakpoints.compactDesktopMin, tier: 'CompactDesktop-lower', expectFull: false, expectRail: true, expectHamburger: true },
    { width: ViewportBreakpoints.tabletMax, tier: 'Tablet-upper', expectFull: false, expectRail: false, expectHamburger: true },
    { width: ViewportBreakpoints.tabletMin, tier: 'Tablet-lower', expectFull: false, expectRail: false, expectHamburger: true },
    { width: ViewportBreakpoints.phoneMax, tier: 'Phone', expectFull: false, expectRail: false, expectHamburger: true },
  ] as const;

  for (const { width, tier, expectFull, expectRail, expectHamburger } of boundaryCases) {
    test(`tier boundary at ${width}px resolves to ${tier} @p1`, async ({ page, tenant }) => {
      expect(tenant.tenantId).toBeTruthy();
      const shell = new ShellPage(page);
      await shell.goto();
      await shell.resizeTo(width);

      if (expectFull) {
        await expect(shell.fullNav).toBeVisible();
      } else {
        await expect(shell.fullNav).toBeHidden();
      }
      if (expectRail) {
        await expect(shell.collapsedRail).toBeVisible();
      } else {
        await expect(shell.collapsedRail).toBeHidden();
      }
      if (expectHamburger) {
        await expect(shell.hamburgerToggle).toBeVisible();
      } else {
        await expect(shell.hamburgerToggle).toBeHidden();
      }
    });
  }

  test('sidebar collapse persists across refresh and resize back to Desktop (AC2 round-trip) @p0', async ({ page, tenant }) => {
    // F17 — tenant fixture is mandatory here: AC2 hydrate path skips when IUserContextAccessor.TenantId
    // is null/empty. Without the fixture, reload would no-op and the test would pass by coincidence.
    expect(tenant.tenantId).toBeTruthy();

    const shell = new ShellPage(page);
    await shell.goto();

    // Round-trip steps:
    //   1. Start at Desktop: 72px labeled rail.
    //   2. Click hamburger: 48px icon-only rail through SidebarToggledAction.
    //   3. Reload: collapsed state persists at Desktop.
    await shell.resizeTo(1920);
    await expect(shell.fullNav).toBeVisible();
    await shell.clickHamburger();
    await expect(shell.collapsedRail).toBeVisible();

    await page.reload();
    await shell.shellRoot.waitFor();
    await expect(shell.collapsedRail).toBeVisible({ timeout: 5_000 });
    await expect(shell.fullNav).toBeHidden();
    await expect(shell.hamburgerToggle).toBeVisible();
  });

  test('Counter bounded context renders one rail tile with one projection menu item (AC1 + AC7) @p0 @smoke', async ({ page, tenant }) => {
    expect(tenant.tenantId).toBeTruthy();
    const shell = new ShellPage(page);
    await shell.goto();
    await shell.resizeTo(1920);

    await expect(shell.counterCategory).toBeVisible();
    await shell.counterFlyoutTrigger.click();
    await expect(shell.counterFlyout).toHaveAttribute('role', 'menu');
    await expect(shell.counterProjectionItem).toBeVisible();
    await expect(shell.counterProjectionItem).toHaveCount(1);
  });

  test('Counter flyout opens from keyboard and Escape restores focus to the tile (AC4) @p0', async ({
    page,
    tenant,
  }) => {
    expect(tenant.tenantId).toBeTruthy();
    const shell = new ShellPage(page);
    await shell.goto();
    await shell.resizeTo(1920);

    await shell.openCounterFlyoutWithKeyboard('Space');

    await expect(shell.counterFlyout).toHaveAttribute('role', 'menu');
    await expect(shell.counterProjectionItem).toBeVisible();

    await page.keyboard.press('Escape');

    await expect(shell.counterProjectionItem).toBeHidden();
    await expect(page.locator(':focus')).toHaveAttribute('data-testid', 'fc-nav-flyout-trigger-Counter');
  });

  test('Counter projection menu item activates from keyboard and marks one active route (AC3 + AC4) @p0', async ({
    page,
    tenant,
  }) => {
    expect(tenant.tenantId).toBeTruthy();
    const shell = new ShellPage(page);
    await shell.goto();
    await shell.resizeTo(1920);

    await shell.openCounterFlyoutWithKeyboard('Enter');
    await shell.counterProjectionItem.focus();
    await page.keyboard.press('Enter');

    await expect(page).toHaveURL(/\/counter\/counter-projection$/);
    await expect(shell.counterCategory).toHaveAttribute('aria-current', 'page');
    await expect(shell.counterProjectionItem).not.toHaveAttribute('aria-current', 'page');
    await expect(page.locator('[data-testid^="fc-nav-context-"][aria-current="page"]')).toHaveCount(1);
  });

  for (const theme of ['Light', 'Dark'] as const satisfies readonly ThemeLabel[]) {
    test(`Counter rail and flyout pass light/dark visual and a11y checks in ${theme.toLowerCase()} theme (AC2 + AC5) @p1`, async ({
      page,
      tenant,
    }, testInfo) => {
      expect(tenant.tenantId).toBeTruthy();
      const shell = new ShellPage(page);
      await shell.goto();
      await shell.resizeTo(1920);

      const settings = new SettingsPage(page);
      await settings.openViaButton();
      await settings.selectTheme(theme);
      await page.getByTestId('fc-settings-done').click();

      await page.goto('/counter/counter-projection');
      await shell.shellRoot.waitFor();
      await shell.counterFlyoutTrigger.click();
      await expect(shell.counterProjectionItem).toBeVisible();

      await assertActiveRailUsesAccentThreadOnly(shell);
      await expectNoBlockingAxeViolations(page, {
        route: `Story 8.5 navigation rail ${theme}`,
        include: [
          '[data-testid="fc-shell-navigation"] [data-testid="fc-navigation-rail"]',
          '[data-testid="fc-shell-navigation"] [data-testid="fc-nav-flyout-Counter"]',
        ],
        requiredSelectors: [
          '[data-testid="fc-shell-navigation"] [data-testid="fc-navigation-rail"]',
          '[data-testid="fc-shell-navigation"] [data-testid="fc-nav-flyout-Counter"]',
          '[data-testid="fc-shell-navigation"] [data-testid="fc-nav-flyout-projection-Counter-CounterProjection"]',
        ],
        artifactPath: testInfo.outputPath(`axe-story-8-5-nav-${theme.toLowerCase()}.json`),
      });
    });
  }
});

const assertActiveRailUsesAccentThreadOnly = async (shell: ShellPage): Promise<void> => {
  await expect(shell.counterCategory).toHaveAttribute('data-active', 'true');

  const visual = await shell.counterCategory.evaluate((element) => {
    const styles = getComputedStyle(element);
    const probe = document.createElement('span');
    probe.style.backgroundColor = 'var(--fc-color-accent, var(--fc-accent-base-color))';
    probe.style.display = 'none';
    element.appendChild(probe);
    const accentBackground = getComputedStyle(probe).backgroundColor;
    probe.remove();

    return {
      accentBackground,
      backgroundColor: styles.backgroundColor,
      borderInlineStartColor: styles.borderInlineStartColor,
      borderInlineStartStyle: styles.borderInlineStartStyle,
      borderInlineStartWidth: styles.borderInlineStartWidth,
    };
  });

  expect(visual.borderInlineStartWidth).toBe('3px');
  expect(visual.borderInlineStartStyle).toBe('solid');
  expect(visual.borderInlineStartColor).toBe(visual.accentBackground);
  expect(visual.backgroundColor).not.toBe(visual.accentBackground);
};
