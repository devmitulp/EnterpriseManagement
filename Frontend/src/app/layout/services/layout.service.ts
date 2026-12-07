import { BreakpointObserver } from '@angular/cdk/layout';
import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

const MOBILE_QUERY = '(max-width: 767.98px)';
const TABLET_QUERY = '(min-width: 768px) and (max-width: 1199.98px)';

/**
 * LayoutService
 *
 * Manages in-memory signal state for the Private Application Shell.
 * Strictly separates desktop collapse state from mobile drawer state.
 */
@Injectable({ providedIn: 'root' })
export class LayoutService {
  private readonly breakpointObserver = inject(BreakpointObserver);
  private readonly destroyRef = inject(DestroyRef);

  private mobileTriggerEl: HTMLElement | null = null;

  readonly isDesktopSidebarCollapsed = signal<boolean>(false);
  readonly isMobileDrawerOpen = signal<boolean>(false);
  readonly isMobileViewport = signal<boolean>(false);
  readonly isTabletViewport = signal<boolean>(false);

  readonly isDesktopViewport = computed(() => !this.isMobileViewport() && !this.isTabletViewport());

  /**
   * Compact 72px icon rail applies on tablet viewports (768px–1199px)
   * or on desktop (>=1200px) when the user explicitly collapses the sidebar.
   */
  readonly isSidebarCompact = computed(
    () => this.isTabletViewport() || (this.isDesktopViewport() && this.isDesktopSidebarCollapsed()),
  );

  /**
   * Modal drawer behavior is active only on mobile viewports (<768px) when opened.
   */
  readonly isMobileModalDrawerOpen = computed(
    () => this.isMobileViewport() && this.isMobileDrawerOpen(),
  );

  constructor() {
    this.breakpointObserver
      .observe([MOBILE_QUERY, TABLET_QUERY])
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((state) => {
        const isMobile = state.breakpoints[MOBILE_QUERY] ?? false;
        const isTablet = state.breakpoints[TABLET_QUERY] ?? false;

        this.isMobileViewport.set(isMobile);
        this.isTabletViewport.set(isTablet);

        // Automatically clean up mobile drawer state when resizing out of mobile
        if (!isMobile && this.isMobileDrawerOpen()) {
          this.isMobileDrawerOpen.set(false);
        }
      });
  }

  registerMobileTrigger(element: HTMLElement | null): void {
    this.mobileTriggerEl = element;
  }

  toggleDesktopSidebar(): void {
    if (!this.isDesktopViewport()) {
      return;
    }
    this.isDesktopSidebarCollapsed.update((collapsed) => !collapsed);
  }

  openMobileDrawer(): void {
    if (!this.isMobileViewport()) {
      return;
    }
    this.isMobileDrawerOpen.set(true);
  }

  closeMobileDrawer(restoreFocus = true): void {
    if (!this.isMobileDrawerOpen()) {
      return;
    }
    this.isMobileDrawerOpen.set(false);

    if (restoreFocus && this.isMobileViewport()) {
      // Defer focus until after Angular removes the `inert` attribute from the workspace.
      setTimeout(() => {
        this.mobileTriggerEl?.focus();
      }, 0);
    }
  }

  toggleMobileDrawer(): void {
    if (this.isMobileDrawerOpen()) {
      this.closeMobileDrawer();
    } else {
      this.openMobileDrawer();
    }
  }
}
