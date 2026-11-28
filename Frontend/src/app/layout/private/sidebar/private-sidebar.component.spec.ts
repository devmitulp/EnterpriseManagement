import { DOCUMENT } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { LayoutService } from '../../services/layout.service';
import { PrivateSidebarComponent } from './private-sidebar.component';

@Component({ selector: 'app-dummy-route', template: '' })
class DummyRouteComponent {}

describe('PrivateSidebarComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PrivateSidebarComponent],
      providers: [
        provideRouter([
          { path: 'dashboard', component: DummyRouteComponent },
          { path: 'employees', component: DummyRouteComponent },
          { path: 'projects', component: DummyRouteComponent },
          { path: 'tasks', component: DummyRouteComponent },
          { path: 'invoices', component: DummyRouteComponent },
          { path: 'payments', component: DummyRouteComponent },
          { path: 'reports', component: DummyRouteComponent },
          { path: 'ai-assistant', component: DummyRouteComponent },
          { path: 'admin/users', component: DummyRouteComponent },
          { path: 'settings', component: DummyRouteComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('should render all 6 navigation groups and 10 approved module links', async () => {
    const fixture = TestBed.createComponent(PrivateSidebarComponent);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    const groups = el.querySelectorAll('.sidebar__group-header');
    const links = el.querySelectorAll('.sidebar__link');

    expect(groups.length).toBe(6);
    expect(links.length).toBe(10);
  });

  it('should synchronize active state and aria-current="page" with router navigation', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(PrivateSidebarComponent);

    await router.navigateByUrl('/invoices');
    fixture.detectChanges();
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    const activeLink = el.querySelector('.sidebar__link.is-active');
    expect(activeLink?.textContent).toContain('Invoice Management');
    expect(activeLink?.getAttribute('aria-current')).toBe('page');
  });

  it('should toggle desktop compact rail state without retaining modal ARIA attributes', async () => {
    const layoutService = TestBed.inject(LayoutService);
    layoutService.isMobileViewport.set(false);
    layoutService.isTabletViewport.set(false);

    const fixture = TestBed.createComponent(PrivateSidebarComponent);
    fixture.detectChanges();

    const aside = (fixture.nativeElement as HTMLElement).querySelector('aside');
    expect(aside?.classList.contains('is-compact')).toBe(false);
    expect(aside?.getAttribute('role')).toBeNull();
    expect(aside?.getAttribute('aria-modal')).toBeNull();

    const toggleBtn = (fixture.nativeElement as HTMLElement).querySelector(
      '.sidebar__toggle',
    ) as HTMLButtonElement;
    toggleBtn.click();
    fixture.detectChanges();

    expect(layoutService.isDesktopSidebarCollapsed()).toBe(true);
    expect(aside?.classList.contains('is-compact')).toBe(true);
    expect(toggleBtn.getAttribute('aria-expanded')).toBe('false');
  });

  it('should open mobile modal drawer, preserve prior body overflow, and close on Escape', async () => {
    const layoutService = TestBed.inject(LayoutService);
    const doc = TestBed.inject(DOCUMENT);
    doc.body.style.overflow = 'auto';
    layoutService.isMobileViewport.set(true);
    layoutService.isTabletViewport.set(false);

    const fixture = TestBed.createComponent(PrivateSidebarComponent);
    layoutService.openMobileDrawer();
    fixture.detectChanges();
    await fixture.whenStable();

    const aside = (fixture.nativeElement as HTMLElement).querySelector('aside');
    expect(aside?.classList.contains('is-mobile-open')).toBe(true);
    expect(aside?.getAttribute('role')).toBe('dialog');
    expect(aside?.getAttribute('aria-modal')).toBe('true');
    expect(doc.body.style.overflow).toBe('hidden');

    doc.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    await fixture.whenStable();

    expect(layoutService.isMobileDrawerOpen()).toBe(false);
    expect(doc.body.style.overflow).toBe('auto');
    doc.body.style.removeProperty('overflow');
  });
});
