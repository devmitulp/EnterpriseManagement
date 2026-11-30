import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { Chart } from 'chart.js';
import { vi } from 'vitest';
import { PrivateHeaderComponent } from '@layout/private/header/private-header.component';
import { applyChartTheme, buildThemedChartOptions, getChartThemePalette } from './chart-theme';
import { THEME_STORAGE_KEY, ThemeService } from './theme.service';

describe('ThemeService', () => {
  let service: ThemeService;
  const originalMatchMedia = window.matchMedia;

  const mockMatchMedia = (matches: boolean): void => {
    Object.defineProperty(window, 'matchMedia', {
      writable: true,
      configurable: true,
      value: vi.fn().mockReturnValue({ matches } as MediaQueryList),
    });
  };

  beforeEach(() => {
    localStorage.removeItem(THEME_STORAGE_KEY);
    document.documentElement.removeAttribute('data-theme');

    TestBed.configureTestingModule({});
    service = TestBed.inject(ThemeService);
  });

  afterEach(() => {
    localStorage.removeItem(THEME_STORAGE_KEY);
    document.documentElement.removeAttribute('data-theme');
    Object.defineProperty(window, 'matchMedia', {
      writable: true,
      configurable: true,
      value: originalMatchMedia,
    });
    vi.restoreAllMocks();
  });

  it('initializes to light by default when no preference is saved and OS is light', () => {
    mockMatchMedia(false);

    service.initializeTheme();

    expect(service.theme()).toBe('light');
    expect(service.isLight()).toBe(true);
    expect(service.isDark()).toBe(false);
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
  });

  it('respects OS dark preference when no saved preference exists', () => {
    mockMatchMedia(true);

    service.initializeTheme();

    expect(service.theme()).toBe('dark');
    expect(service.isDark()).toBe(true);
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
  });

  it('prefers saved localStorage preference over OS preference', () => {
    localStorage.setItem(THEME_STORAGE_KEY, 'light');
    mockMatchMedia(true);

    service.initializeTheme();

    expect(service.theme()).toBe('light');
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
  });

  it('toggles theme between light and dark and persists selection', () => {
    service.setTheme('light');
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');

    service.toggleTheme();
    expect(service.theme()).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe('dark');

    service.toggleTheme();
    expect(service.theme()).toBe('light');
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe('light');
  });

  it('avoids duplicate DOM setAttribute calls when theme is already active', () => {
    service.setTheme('dark');
    const setAttrSpy = vi.spyOn(document.documentElement, 'setAttribute');

    service.setTheme('dark');

    expect(setAttrSpy).not.toHaveBeenCalled();
  });
});

describe('PrivateHeaderComponent Theme Toggle Integration', () => {
  beforeEach(async () => {
    localStorage.removeItem(THEME_STORAGE_KEY);
    document.documentElement.removeAttribute('data-theme');

    await TestBed.configureTestingModule({
      imports: [PrivateHeaderComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  afterEach(() => {
    localStorage.removeItem(THEME_STORAGE_KEY);
    document.documentElement.removeAttribute('data-theme');
  });

  it('toggles global theme via header button and updates ARIA attributes', () => {
    const themeService = TestBed.inject(ThemeService);
    themeService.setTheme('light', false);

    const fixture = TestBed.createComponent(PrivateHeaderComponent);
    fixture.detectChanges();

    const toggleBtn: HTMLButtonElement | null =
      fixture.nativeElement.querySelector('.header__theme-toggle');
    expect(toggleBtn).not.toBeNull();
    expect(toggleBtn?.getAttribute('aria-pressed')).toBe('false');
    expect(toggleBtn?.getAttribute('aria-label')).toBe('Switch to dark theme');

    toggleBtn?.click();
    fixture.detectChanges();

    expect(themeService.theme()).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(toggleBtn?.getAttribute('aria-pressed')).toBe('true');
    expect(toggleBtn?.getAttribute('aria-label')).toBe('Switch to light theme');
  });
});

describe('Chart.js Theme Foundation', () => {
  it('provides approved Nordic Light and Midnight Dark chart palettes', () => {
    const light = getChartThemePalette('light');
    const dark = getChartThemePalette('dark');

    expect(light.primaryTeal).toBe('#0d9488');
    expect(light.tooltipBg).toBe('#ffffff');
    expect(dark.primaryTeal).toBe('#14b8a6');
    expect(dark.tooltipBg).toBe('#162038');
  });

  it('builds themed ChartOptions and updates existing chart instances in place', () => {
    const options = buildThemedChartOptions('light');
    expect(options.responsive).toBe(true);
    expect(options.maintainAspectRatio).toBe(false);

    const updateSpy = vi.fn();
    const mockChart = {
      options,
      update: updateSpy,
    } as unknown as Chart;

    applyChartTheme(mockChart, 'dark');

    expect(mockChart.options.color).toBe('#cbd5e1');
    expect(updateSpy).toHaveBeenCalledWith('none');
  });
});
