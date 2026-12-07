import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Location } from '@angular/common';
import { PublicLayoutComponent } from './public-layout.component';
import { PublicHeaderComponent } from './header/public-header.component';
import { PublicFooterComponent } from './footer/public-footer.component';
import { routes } from '../../app.routes';

describe('PublicLayoutComponent', () => {
  let fixture: ComponentFixture<PublicLayoutComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PublicLayoutComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicLayoutComponent);
    fixture.detectChanges();
  });

  it('renders public header, main landmark with router-outlet, and public footer', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('app-public-header')).not.toBeNull();

    const main = el.querySelector('main#public-main-content');
    expect(main).not.toBeNull();
    expect(main?.getAttribute('tabindex')).toBe('-1');
    expect(main?.querySelector('router-outlet')).not.toBeNull();

    expect(el.querySelector('app-public-footer')).not.toBeNull();
  });

  it('does not render any private layout components', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('app-private-sidebar')).toBeNull();
    expect(el.querySelector('app-private-header')).toBeNull();
    expect(el.querySelector('app-private-footer')).toBeNull();
  });
});

describe('PublicHeaderComponent', () => {
  let fixture: ComponentFixture<PublicHeaderComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PublicHeaderComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicHeaderComponent);
    fixture.detectChanges();
  });

  it('renders EnterpriseManagement brand link to /auth/login', () => {
    const brand: HTMLAnchorElement | null =
      fixture.nativeElement.querySelector('.public-header__brand');
    expect(brand).not.toBeNull();
    expect(brand?.textContent).toContain('EnterpriseManagement');
    expect(brand?.getAttribute('href')).toBe('/auth/login');
  });

  it('renders flag-only language trigger with gb.svg (24x12) by default', () => {
    const trigger: HTMLButtonElement | null =
      fixture.nativeElement.querySelector('.public-header__lang-btn');
    expect(trigger).not.toBeNull();
    expect(trigger?.getAttribute('aria-label')).toBe('Language: English');
    expect(trigger?.getAttribute('aria-expanded')).toBe('false');
    expect(trigger?.getAttribute('aria-haspopup')).toBe('menu');

    const flag: HTMLImageElement | null | undefined = trigger?.querySelector('img');
    expect(flag).not.toBeNull();
    expect(flag?.getAttribute('src')).toBe('assets/flags/gb.svg');
    expect(flag?.getAttribute('width')).toBe('24');
    expect(flag?.getAttribute('height')).toBe('12');
    expect(flag?.getAttribute('alt')).toBe('');
  });

  it('opens menu, supports ArrowDown/ArrowUp/Home/End/Escape, and restores focus', async () => {
    const trigger: HTMLButtonElement =
      fixture.nativeElement.querySelector('.public-header__lang-btn');
    trigger.focus();
    trigger.click();
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    const menu: HTMLElement | null =
      fixture.nativeElement.querySelector('.public-header__dropdown');
    expect(menu?.getAttribute('role')).toBe('menu');

    const items = Array.from(
      fixture.nativeElement.querySelectorAll('[role="menuitemradio"]')
    ) as HTMLButtonElement[];
    expect(items.length).toBe(2);
    expect(items[0].getAttribute('aria-checked')).toBe('true');
    expect(items[1].getAttribute('aria-checked')).toBe('false');

    const esFlag = items[1].querySelector('img');
    expect(esFlag?.getAttribute('src')).toBe('assets/flags/es.svg');
    expect(esFlag?.getAttribute('width')).toBe('21');
    expect(esFlag?.getAttribute('height')).toBe('14');
    expect(esFlag?.getAttribute('alt')).toBe('');

    menu?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    fixture.detectChanges();
    expect(document.activeElement).toBe(items[1]);

    menu?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowUp', bubbles: true }));
    fixture.detectChanges();
    expect(document.activeElement).toBe(items[0]);

    menu?.dispatchEvent(new KeyboardEvent('keydown', { key: 'End', bubbles: true }));
    fixture.detectChanges();
    expect(document.activeElement).toBe(items[1]);

    menu?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home', bubbles: true }));
    fixture.detectChanges();
    expect(document.activeElement).toBe(items[0]);

    menu?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.public-header__dropdown')).toBeNull();
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    expect(document.activeElement).toBe(trigger);
  });

  it('switches language to Spanish and closes menu on selection, and closes on Tab', () => {
    const trigger: HTMLButtonElement =
      fixture.nativeElement.querySelector('.public-header__lang-btn');
    trigger.click();
    fixture.detectChanges();

    const items = Array.from(
      fixture.nativeElement.querySelectorAll('[role="menuitemradio"]')
    ) as HTMLButtonElement[];
    items[1].click();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.public-header__dropdown')).toBeNull();
    expect(trigger.getAttribute('aria-label')).toBe('Language: Español');
    expect(trigger.querySelector('img')?.getAttribute('src')).toBe('assets/flags/es.svg');

    // Re-open and test Tab dismissal
    trigger.click();
    fixture.detectChanges();
    const menu: HTMLElement | null =
      fixture.nativeElement.querySelector('.public-header__dropdown');
    menu?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true }));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.public-header__dropdown')).toBeNull();
  });
});

describe('PublicFooterComponent', () => {
  let fixture: ComponentFixture<PublicFooterComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PublicFooterComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicFooterComponent);
    fixture.detectChanges();
  });

  it('renders current year copyright and platform classification without fake status', () => {
    const footer: HTMLElement | null = fixture.nativeElement.querySelector('footer');
    expect(footer).not.toBeNull();
    const year = String(new Date().getFullYear());
    expect(footer?.textContent).toContain(year);
    expect(footer?.textContent).toContain('EnterpriseManagement');
    expect(footer?.textContent).toContain('Single-Organization Enterprise Platform');
  });
});

describe('Public & Private Routing Integration', () => {
  let router: Router;
  let location: Location;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [provideRouter(routes)],
    }).compileComponents();

    router = TestBed.inject(Router);
    location = TestBed.inject(Location);
  });

  it('redirects root path "" to /auth/login under PublicLayoutComponent', async () => {
    await router.navigateByUrl('');
    expect(location.path()).toBe('/auth/login');
    const rootRoute = router.routerState.root.firstChild;
    expect(rootRoute?.component).toBe(PublicLayoutComponent);
  });

  it('renders /not-found under PublicLayoutComponent and redirects unknown URLs to /not-found', async () => {
    await router.navigateByUrl('/some-unknown-page');
    expect(location.path()).toBe('/not-found');
    expect(router.routerState.root.firstChild?.component).toBe(PublicLayoutComponent);
  });

  it('renders /error under PublicLayoutComponent', async () => {
    await router.navigateByUrl('/error');
    expect(location.path()).toBe('/error');
    expect(router.routerState.root.firstChild?.component).toBe(PublicLayoutComponent);
  });

  it('preserves /dashboard under PrivateLayoutComponent', async () => {
    await router.navigateByUrl('/dashboard');
    expect(location.path()).toBe('/dashboard');
    const compName = router.routerState.root.firstChild?.component?.name ?? '';
    expect(compName).toContain('PrivateLayoutComponent');
  });
});
