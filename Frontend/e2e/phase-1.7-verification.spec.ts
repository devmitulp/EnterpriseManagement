import { expect, test, type Locator, type Page } from '@playwright/test';

const PRIVATE_ROUTES = [
  { path: '/dashboard', moduleName: 'Dashboard & Analytics', groupName: 'Workspace' },
  { path: '/employees', moduleName: 'Employee Management', groupName: 'Organization' },
  { path: '/projects', moduleName: 'Project Management', groupName: 'Projects & Work' },
  { path: '/tasks', moduleName: 'Task Management', groupName: 'Projects & Work' },
  { path: '/invoices', moduleName: 'Invoice Management', groupName: 'Finance' },
  { path: '/payments', moduleName: 'Payment Management', groupName: 'Finance' },
  { path: '/reports', moduleName: 'Reports & Analytics', groupName: 'Intelligence' },
  { path: '/ai-assistant', moduleName: 'AI Business Assistant', groupName: 'Intelligence' },
  {
    path: '/admin/users',
    moduleName: 'Authentication & User Management',
    groupName: 'Administration',
  },
  { path: '/settings', moduleName: 'Application Settings', groupName: 'Administration' },
] as const;

const VIEWPORT_WIDTHS = [
  320, 375, 430, 575, 576, 767, 768, 900, 991, 992, 1199, 1200, 1366, 1399, 1400, 1920,
] as const;

interface BoxRect {
  left: number;
  top: number;
  right: number;
  bottom: number;
  width: number;
  height: number;
}

async function waitForAngularReady(page: Page): Promise<void> {
  await page.waitForLoadState('networkidle');
  await page.evaluate(
    () =>
      new Promise<void>((resolve) => {
        requestAnimationFrame(() => requestAnimationFrame(() => resolve()));
      }),
  );
}

async function assertNoHorizontalOverflow(page: Page, contextLabel: string): Promise<void> {
  const dimensions = await page.evaluate(() => ({
    viewportWidth: window.innerWidth,
    documentWidth: document.documentElement.scrollWidth,
    bodyWidth: document.body.scrollWidth,
  }));

  expect(
    dimensions.documentWidth,
    `${contextLabel}: documentElement.scrollWidth (${dimensions.documentWidth}) > innerWidth (${dimensions.viewportWidth})`,
  ).toBeLessThanOrEqual(dimensions.viewportWidth);

  expect(
    dimensions.bodyWidth,
    `${contextLabel}: document.body.scrollWidth (${dimensions.bodyWidth}) > innerWidth (${dimensions.viewportWidth})`,
  ).toBeLessThanOrEqual(dimensions.viewportWidth);
}

async function assertNoControlOverlap(locator: Locator, contextLabel: string): Promise<void> {
  const rects = await locator.evaluateAll((elements) =>
    elements
      .map((el) => {
        const style = window.getComputedStyle(el);
        const rect = el.getBoundingClientRect();
        if (style.display === 'none' || style.visibility === 'hidden' || rect.width === 0) {
          return null;
        }
        return {
          left: rect.left,
          top: rect.top,
          right: rect.right,
          bottom: rect.bottom,
          width: rect.width,
          height: rect.height,
        };
      })
      .filter((r): r is BoxRect => r !== null),
  );

  for (let i = 0; i < rects.length; i++) {
    for (let j = i + 1; j < rects.length; j++) {
      const a = rects[i];
      const b = rects[j];
      const overlaps =
        a.left < b.right - 1 &&
        a.right > b.left + 1 &&
        a.top < b.bottom - 1 &&
        a.bottom > b.top + 1;
      expect(overlaps, `${contextLabel}: controls ${i} and ${j} overlap`).toBe(false);
    }
  }
}

test.describe('Phase 1.7 Automated Browser Verification', () => {
  test('Suite A & E: Routes, Layouts, and Browser Diagnostics', async ({ page, browser }) => {
    const pageErrors: string[] = [];
    const consoleErrors: string[] = [];
    const failedRequests: string[] = [];

    page.on('pageerror', (err) => pageErrors.push(err.message));
    page.on('console', (msg) => {
      if (msg.type() === 'error') {
        consoleErrors.push(msg.text());
      }
    });
    page.on('response', (res) => {
      if (res.status() >= 400) {
        failedRequests.push(`${res.status()} ${res.url()}`);
      }
    });

    // Root "/" redirects to /auth/login under PublicLayoutComponent
    await page.goto('/');
    await waitForAngularReady(page);
    expect(new URL(page.url()).pathname).toBe('/auth/login');
    await expect(page.locator('app-public-layout')).toBeVisible();
    await expect(page.locator('app-private-sidebar')).toHaveCount(0);
    await expect(page.locator('#placeholder-heading')).toHaveText('Sign In');

    // All 10 approved private preview routes render under PrivateLayoutComponent
    for (const route of PRIVATE_ROUTES) {
      await page.goto(route.path);
      await waitForAngularReady(page);
      expect(new URL(page.url()).pathname).toBe(route.path);
      await expect(page.locator('app-private-layout')).toBeVisible();
      await expect(page.locator('app-private-sidebar')).toBeVisible();
      await expect(page.locator('app-private-header')).toBeVisible();
      await expect(page.locator('app-private-footer')).toBeVisible();
      await expect(page.locator('app-public-layout')).toHaveCount(0);
      await expect(page.locator('#placeholder-heading')).toHaveText(route.moduleName);
    }

    // /not-found, /error, and unknown URL redirect
    await page.goto('/not-found');
    await waitForAngularReady(page);
    await expect(page.locator('app-public-layout')).toBeVisible();
    await expect(page.locator('#placeholder-heading')).toHaveText('Page Not Found');

    await page.goto('/error');
    await waitForAngularReady(page);
    await expect(page.locator('app-public-layout')).toBeVisible();
    await expect(page.locator('#placeholder-heading')).toHaveText('Application Error');

    await page.goto('/non-existent-phase-1-7-route');
    await waitForAngularReady(page);
    expect(new URL(page.url()).pathname).toBe('/not-found');
    await expect(page.locator('app-public-layout')).toBeVisible();

    // Verify root Toast & ConfirmDialog hosts exist
    await expect(page.locator('app-root p-toast')).toHaveCount(1);
    await expect(page.locator('app-root p-confirmdialog')).toHaveCount(1);

    // eslint-disable-next-line no-console
    console.log(`CHROME_VERSION=${browser.version()}`);
    expect(pageErrors).toEqual([]);
    expect(consoleErrors).toEqual([]);
    expect(failedRequests).toEqual([]);
  });

  for (const width of VIEWPORT_WIDTHS) {
    const height = width < 768 ? 667 : 900;

    test(`Suite B (${width}px): Responsive overflow, header overlap, and sidebar geometry`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height });

      await page.goto('/dashboard');
      await waitForAngularReady(page);
      await assertNoHorizontalOverflow(page, `Private ${width}px`);
      await assertNoControlOverlap(
        page.locator('.header__bar button, .header__bar a'),
        `Private Header ${width}px`,
      );

      const sidebar = page.locator('#private-sidebar');
      const sidebarBox = await sidebar.boundingBox();
      if (width < 768) {
        const isVisible = await sidebar.evaluate(
          (el) => window.getComputedStyle(el).visibility !== 'hidden',
        );
        expect(isVisible).toBe(false);
      } else if (width < 1200) {
        expect(Math.round(sidebarBox?.width ?? 0)).toBe(72);
      } else {
        expect(Math.round(sidebarBox?.width ?? 0)).toBe(260);
      }

      await page.goto('/auth/login');
      await waitForAngularReady(page);
      await assertNoHorizontalOverflow(page, `Public ${width}px`);
      await assertNoControlOverlap(
        page.locator('.public-header a, .public-header button'),
        `Public Header ${width}px`,
      );
    });
  }

  test('Suite C: Light/Dark theme toggle, reload persistence, and Public/Private consistency', async ({
    page,
  }) => {
    await page.setViewportSize({ width: 1200, height: 800 });
    await page.goto('/dashboard');
    await waitForAngularReady(page);

    const html = page.locator('html');
    const toggle = page.locator('.header__theme-toggle');

    // Toggle to Dark theme
    await toggle.click();
    await expect(html).toHaveAttribute('data-theme', 'dark');

    // Reload and confirm persistence
    await page.reload();
    await waitForAngularReady(page);
    await expect(html).toHaveAttribute('data-theme', 'dark');

    // Navigate to Public Layout and confirm theme consistency
    await page.goto('/auth/login');
    await waitForAngularReady(page);
    await expect(html).toHaveAttribute('data-theme', 'dark');

    // Toggle back to Light theme
    await page.goto('/dashboard');
    await waitForAngularReady(page);
    await page.locator('.header__theme-toggle').click();
    await expect(html).toHaveAttribute('data-theme', 'light');
  });

  test('Suite D: Desktop sidebar toggle, mobile drawer/backdrop/Escape, dropdowns, search, and keyboard nav', async ({
    page,
  }) => {
    // 1. Desktop (1200x800) sidebar expand/collapse & navigation
    await page.setViewportSize({ width: 1200, height: 800 });
    await page.goto('/dashboard');
    await waitForAngularReady(page);

    const sidebar = page.locator('#private-sidebar');
    expect(Math.round((await sidebar.boundingBox())?.width ?? 0)).toBe(260);

    await page.locator('.header__sidebar-toggle').click();
    await page.waitForTimeout(300);
    expect(Math.round((await sidebar.boundingBox())?.width ?? 0)).toBe(72);

    await page.locator('.header__sidebar-toggle').click();
    await page.waitForTimeout(300);
    expect(Math.round((await sidebar.boundingBox())?.width ?? 0)).toBe(260);

    // Navigation link opens configured route & updates breadcrumb
    await page.locator('#private-sidebar a[href="/projects"]').click();
    await waitForAngularReady(page);
    expect(new URL(page.url()).pathname).toBe('/projects');
    await expect(page.locator('#placeholder-heading')).toHaveText('Project Management');

    // Private Header Language (EN/ES), Notifications, Account dropdowns
    const langBtn = page.locator('.header__lang-trigger');
    await langBtn.click();
    await expect(page.locator('[role="menuitemradio"]').first()).toBeFocused();
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('Enter');
    await expect(langBtn).toHaveAttribute('aria-label', 'Language: Español');

    await page.locator('button[aria-label="Notifications"]').click();
    await expect(page.locator('#header-notifications-panel')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(page.locator('#header-notifications-panel')).toHaveCount(0);

    await page.locator('button[aria-label="Account menu"]').click();
    await expect(page.locator('[role="menu"][aria-label="Account options"]')).toBeVisible();
    await page.keyboard.press('Escape');

    // 2. Mobile (375x667) drawer open/close, backdrop, Escape, focus restoration, mobile search
    await page.setViewportSize({ width: 375, height: 667 });
    await page.goto('/dashboard');
    await waitForAngularReady(page);

    const hamburger = page.locator('.header__mobile-trigger');
    await hamburger.click();
    await waitForAngularReady(page);
    await expect(sidebar).toHaveClass(/is-mobile-open/);
    expect(Math.round((await sidebar.boundingBox())?.width ?? 0)).toBe(280);

    // Tab stays inside drawer & Escape restores focus
    await page.keyboard.press('Tab');
    expect(
      await page.evaluate(() => Boolean(document.activeElement?.closest('#private-sidebar'))),
    ).toBe(true);

    await page.keyboard.press('Escape');
    await waitForAngularReady(page);
    await expect(sidebar).not.toHaveClass(/is-mobile-open/);
    expect(
      await page.evaluate(() =>
        Boolean(document.activeElement?.classList.contains('header__mobile-trigger')),
      ),
    ).toBe(true);

    // Backdrop dismisses drawer
    await hamburger.click();
    await waitForAngularReady(page);
    await page.locator('.sidebar__backdrop').click({ position: { x: 330, y: 300 } });
    await waitForAngularReady(page);
    await expect(sidebar).not.toHaveClass(/is-mobile-open/);

    // Mobile search toggle
    await page.locator('.header__mobile-search-btn').click();
    await expect(page.locator('#header-mobile-search')).toBeVisible();

    // 3. Public Header keyboard language & visible focus check
    await page.goto('/auth/login');
    await waitForAngularReady(page);
    const pubLangBtn = page.locator('.public-header__lang-btn');
    await pubLangBtn.focus();
    const hasFocusOutline = await pubLangBtn.evaluate(
      (el) => window.getComputedStyle(el).outlineStyle !== 'none',
    );
    expect(hasFocusOutline).toBe(true);
    await pubLangBtn.click();
    await expect(page.locator('[role="menuitemradio"]').first()).toBeFocused();
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('Enter');
    await expect(pubLangBtn).toHaveAttribute('aria-label', 'Language: Español');
  });
});
