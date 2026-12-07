import { DOCUMENT } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { LayoutService } from '../../services/layout.service';
import { PrivateHeaderComponent } from './private-header.component';

@Component({ selector: 'app-dummy-header-route', template: '' })
class DummyHeaderRouteComponent {}

describe('PrivateHeaderComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PrivateHeaderComponent],
      providers: [
        provideRouter([
          { path: 'dashboard', component: DummyHeaderRouteComponent },
          { path: 'projects', component: DummyHeaderRouteComponent },
          { path: 'invoices', component: DummyHeaderRouteComponent },
          { path: 'ai-assistant', component: DummyHeaderRouteComponent },
          { path: 'settings', component: DummyHeaderRouteComponent },
          {
            path: 'not-found',
            component: DummyHeaderRouteComponent,
            data: { groupName: 'Application', moduleName: 'Page Not Found' },
          },
        ]),
      ],
    }).compileComponents();
  });

  it('should update breadcrumb context dynamically across module and not-found routes', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(PrivateHeaderComponent);

    const cases = [
      { url: '/dashboard', group: 'Workspace', page: 'Dashboard & Analytics' },
      { url: '/projects', group: 'Projects & Work', page: 'Project Management' },
      { url: '/invoices', group: 'Finance', page: 'Invoice Management' },
      { url: '/ai-assistant', group: 'Intelligence', page: 'AI Business Assistant' },
      { url: '/settings', group: 'Administration', page: 'Application Settings' },
      { url: '/not-found', group: 'Application', page: 'Page Not Found' },
    ];

    const el = fixture.nativeElement as HTMLElement;
    for (const c of cases) {
      await router.navigateByUrl(c.url);
      fixture.detectChanges();
      await fixture.whenStable();

      expect(el.querySelector('.header__breadcrumb-group')?.textContent?.trim()).toBe(c.group);
      expect(el.querySelector('.header__breadcrumb-current')?.textContent?.trim()).toBe(c.page);
    }
  });

  it('should toggle desktop sidebar state via header button', async () => {
    const layoutService = TestBed.inject(LayoutService);
    layoutService.isMobileViewport.set(false);
    layoutService.isTabletViewport.set(false);

    const fixture = TestBed.createComponent(PrivateHeaderComponent);
    fixture.detectChanges();

    const toggleBtn = (fixture.nativeElement as HTMLElement).querySelector(
      '.header__sidebar-toggle',
    ) as HTMLButtonElement;
    expect(toggleBtn).not.toBeNull();
    expect(toggleBtn.getAttribute('aria-expanded')).toBe('true');

    toggleBtn.click();
    fixture.detectChanges();

    expect(layoutService.isDesktopSidebarCollapsed()).toBe(true);
    expect(toggleBtn.getAttribute('aria-expanded')).toBe('false');
  });

  it('should render separate Hamburger and Search buttons on mobile without overlap and toggle drawer/search', async () => {
    const layoutService = TestBed.inject(LayoutService);
    layoutService.isMobileViewport.set(true);
    layoutService.isTabletViewport.set(false);

    const fixture = TestBed.createComponent(PrivateHeaderComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    const mobileBtn = el.querySelector('.header__mobile-trigger') as HTMLButtonElement;
    const searchBtn = el.querySelector('.header__mobile-search-btn') as HTMLButtonElement;

    expect(mobileBtn).not.toBeNull();
    expect(searchBtn).not.toBeNull();
    expect(mobileBtn).not.toBe(searchBtn);
    expect(mobileBtn.closest('.header__left')).not.toBeNull();
    expect(searchBtn.closest('.header__actions')).not.toBeNull();

    // Toggle mobile search
    searchBtn.click();
    fixture.detectChanges();
    expect(el.querySelector('#header-mobile-search')).not.toBeNull();
    expect(searchBtn.getAttribute('aria-expanded')).toBe('true');

    // Open mobile drawer via hamburger
    mobileBtn.click();
    fixture.detectChanges();
    expect(layoutService.isMobileDrawerOpen()).toBe(true);
  });

  it('should manage notifications disclosure ARIA and restore focus on Escape', async () => {
    const doc = TestBed.inject(DOCUMENT);
    const fixture = TestBed.createComponent(PrivateHeaderComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const notifBtn = el.querySelector('button[aria-label="Notifications"]') as HTMLButtonElement;
    expect(notifBtn.getAttribute('aria-haspopup')).toBeNull();
    expect(notifBtn.getAttribute('aria-expanded')).toBe('false');
    expect(notifBtn.getAttribute('aria-controls')).toBe('header-notifications-panel');

    notifBtn.click();
    fixture.detectChanges();
    expect(notifBtn.getAttribute('aria-expanded')).toBe('true');

    const panel = el.querySelector('#header-notifications-panel') as HTMLElement;
    expect(panel).not.toBeNull();
    expect(panel.getAttribute('role')).toBe('region');

    doc.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(notifBtn.getAttribute('aria-expanded')).toBe('false');
    expect(el.querySelector('#header-notifications-panel')).toBeNull();
    expect(doc.activeElement).toBe(notifBtn);
  });

  it('should render flag-only language trigger across viewports, update on selection, and preserve keyboard nav', async () => {
    const doc = TestBed.inject(DOCUMENT);
    const fixture = TestBed.createComponent(PrivateHeaderComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const langBtn = el.querySelector('.header__lang-trigger') as HTMLButtonElement;
    const closedFlag = langBtn.querySelector('img.header__flag') as HTMLImageElement;

    expect(closedFlag).not.toBeNull();
    expect(closedFlag.getAttribute('src')).toBe('assets/flags/gb.svg');
    expect(closedFlag.getAttribute('alt')).toBe('');
    expect(langBtn.getAttribute('aria-label')).toBe('Language: English');
    expect(langBtn.textContent?.trim()).toBe('');
    expect(langBtn.querySelector('fa-icon')).toBeNull();

    langBtn.click();
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));

    const dropdown = el.querySelector('.header__dropdown') as HTMLElement;
    const items = Array.from(
      dropdown.querySelectorAll<HTMLButtonElement>('[role="menuitemradio"]'),
    );
    expect(items.length).toBe(2);
    expect(items[0].querySelector('img.header__flag')?.getAttribute('src')).toBe(
      'assets/flags/gb.svg',
    );
    expect(items[0].textContent).toContain('English');
    expect(items[1].querySelector('img.header__flag')?.getAttribute('src')).toBe(
      'assets/flags/es.svg',
    );
    expect(items[1].textContent).toContain('Español');
    expect(doc.activeElement).toBe(items[0]);

    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    expect(doc.activeElement).toBe(items[1]);

    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home', bubbles: true }));
    expect(doc.activeElement).toBe(items[0]);

    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'End', bubbles: true }));
    expect(doc.activeElement).toBe(items[1]);

    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowUp', bubbles: true }));
    expect(doc.activeElement).toBe(items[0]);

    items[1].click();
    fixture.detectChanges();
    const updatedClosedFlag = langBtn.querySelector('img.header__flag') as HTMLImageElement;
    expect(updatedClosedFlag.getAttribute('src')).toBe('assets/flags/es.svg');
    expect(langBtn.getAttribute('aria-label')).toBe('Language: Español');
    expect(langBtn.textContent?.trim()).toBe('');
    expect(doc.activeElement).toBe(langBtn);

    // Reopen and test Escape focus restoration
    langBtn.click();
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));
    doc.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(el.querySelector('.header__dropdown')).toBeNull();
    expect(doc.activeElement).toBe(langBtn);

    // Reopen and test Tab dismissal
    langBtn.click();
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));
    const reopenedDropdown = el.querySelector('.header__dropdown') as HTMLElement;
    reopenedDropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true }));
    fixture.detectChanges();
    expect(el.querySelector('.header__dropdown')).toBeNull();
  });

  it('should support keyboard navigation, Space activation, Tab close, and Escape focus restoration on profile menu', async () => {
    const doc = TestBed.inject(DOCUMENT);
    const fixture = TestBed.createComponent(PrivateHeaderComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const profileBtn = el.querySelector('button[aria-label="Account menu"]') as HTMLButtonElement;
    profileBtn.click();
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));

    const dropdown = el.querySelector('.header__dropdown') as HTMLElement;
    const settingsItem = dropdown.querySelector('[role="menuitem"]') as HTMLAnchorElement;
    expect(settingsItem).not.toBeNull();
    expect(doc.activeElement).toBe(settingsItem);

    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    expect(doc.activeElement).toBe(settingsItem);
    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home', bubbles: true }));
    expect(doc.activeElement).toBe(settingsItem);
    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'End', bubbles: true }));
    expect(doc.activeElement).toBe(settingsItem);

    dropdown.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true }));
    fixture.detectChanges();
    expect(el.querySelector('.header__dropdown')).toBeNull();

    profileBtn.click();
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));
    doc.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(el.querySelector('.header__dropdown')).toBeNull();
    expect(doc.activeElement).toBe(profileBtn);

    profileBtn.click();
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));
    const reopenedDropdown = el.querySelector('.header__dropdown') as HTMLElement;
    reopenedDropdown.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true }));
    fixture.detectChanges();
    expect(el.querySelector('.header__dropdown')).toBeNull();
  });
});
