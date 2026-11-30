import { DOCUMENT } from '@angular/common';
import { computed, inject, Injectable, signal } from '@angular/core';

export type ThemeMode = 'light' | 'dark';

export const THEME_STORAGE_KEY = 'em_theme_preference';

/**
 * ThemeService
 *
 * Centralized, signal-based runtime theme engine for EnterpriseManagement.
 * Synchronizes the root `data-theme` attribute (`light` | `dark`) across both
 * Public and Private application layouts without full page reloads.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly _theme = signal<ThemeMode>('light');

  readonly theme = this._theme.asReadonly();
  readonly isDark = computed(() => this._theme() === 'dark');
  readonly isLight = computed(() => this._theme() === 'light');

  /**
   * Initializes the active theme from stored user preference or OS preference.
   * Does not overwrite stored preference unless explicitly changed by the user.
   */
  initializeTheme(): void {
    const resolved = this.resolveInitialTheme();
    this.applyTheme(resolved, false);
  }

  /**
   * Sets the active theme and persists the user's explicit selection.
   */
  setTheme(mode: ThemeMode, persist = true): void {
    this.applyTheme(mode, persist);
  }

  /**
   * Toggles between Light (`light`) and Dark (`dark`) themes.
   */
  toggleTheme(): void {
    this.setTheme(this._theme() === 'dark' ? 'light' : 'dark');
  }

  private resolveInitialTheme(): ThemeMode {
    const stored = this.readStoredTheme();
    if (stored) {
      return stored;
    }

    const win = this.document.defaultView;
    if (win && typeof win.matchMedia === 'function') {
      return win.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    }

    return 'light';
  }

  private applyTheme(mode: ThemeMode, persist: boolean): void {
    if (this._theme() !== mode) {
      this._theme.set(mode);
    }

    const rootEl = this.document.documentElement;
    if (rootEl && rootEl.getAttribute('data-theme') !== mode) {
      rootEl.setAttribute('data-theme', mode);
    }

    if (persist) {
      this.writeStoredTheme(mode);
    }
  }

  private readStoredTheme(): ThemeMode | null {
    try {
      const value = this.document.defaultView?.localStorage.getItem(THEME_STORAGE_KEY);
      return value === 'light' || value === 'dark' ? value : null;
    } catch {
      return null;
    }
  }

  private writeStoredTheme(mode: ThemeMode): void {
    try {
      this.document.defaultView?.localStorage.setItem(THEME_STORAGE_KEY, mode);
    } catch {
      // Ignore storage quota / privacy mode errors cleanly
    }
  }
}
