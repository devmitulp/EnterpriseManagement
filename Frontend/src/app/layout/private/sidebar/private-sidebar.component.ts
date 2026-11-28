import { DOCUMENT } from '@angular/common';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  HostListener,
  inject,
  Renderer2,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faChevronLeft, faChevronRight, faXmark } from '@fortawesome/free-solid-svg-icons';
import { Tooltip } from 'primeng/tooltip';
import { filter } from 'rxjs';
import { PRIVATE_NAVIGATION_GROUPS } from '../../config/private-navigation.config';
import { LayoutService } from '../../services/layout.service';

const FOCUSABLE_SELECTOR =
  'a[href], button:not([disabled]), input:not([disabled]), [tabindex]:not([tabindex="-1"])';

/**
 * PrivateSidebarComponent
 *
 * Grouped navigation sidebar for the Private Application Shell.
 * Hosts the desktop collapse toggle inside its branding/header area for Phase 1.3.3
 * (can migrate to PrivateHeaderComponent in Phase 1.3.4).
 */
@Component({
  selector: 'app-private-sidebar',
  imports: [RouterLink, RouterLinkActive, FaIconComponent, Tooltip],
  templateUrl: './private-sidebar.component.html',
  styleUrl: './private-sidebar.component.scss',
})
export class PrivateSidebarComponent {
  protected readonly layoutService = inject(LayoutService);
  private readonly router = inject(Router);
  private readonly renderer = inject(Renderer2);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  private readonly sidebarAside = viewChild<ElementRef<HTMLElement>>('sidebarAside');
  private readonly mobileCloseBtn = viewChild<ElementRef<HTMLButtonElement>>('mobileCloseBtn');

  private previousBodyOverflow: string | null = null;
  private isBodyScrollLocked = false;

  protected readonly navigationGroups = PRIVATE_NAVIGATION_GROUPS;
  protected readonly faChevronLeft = faChevronLeft;
  protected readonly faChevronRight = faChevronRight;
  protected readonly faXmark = faXmark;

  protected readonly isCompact = computed(() => this.layoutService.isSidebarCompact());
  protected readonly isMobileModalOpen = computed(() =>
    this.layoutService.isMobileModalDrawerOpen(),
  );

  constructor() {
    effect(() => {
      if (this.isMobileModalOpen()) {
        this.lockBodyScroll();
        queueMicrotask(() => {
          this.mobileCloseBtn()?.nativeElement.focus();
        });
      } else {
        this.restoreBodyScroll();
      }
    });

    // Close mobile drawer on route navigation and move focus to #main-content
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        if (this.layoutService.isMobileDrawerOpen()) {
          this.layoutService.closeMobileDrawer(false);
          setTimeout(() => {
            this.document.getElementById('main-content')?.focus();
          }, 0);
        }
      });

    this.destroyRef.onDestroy(() => {
      this.restoreBodyScroll();
    });
  }

  @HostListener('document:keydown.escape')
  protected onEscapeKey(): void {
    if (this.isMobileModalOpen()) {
      this.layoutService.closeMobileDrawer(true);
    }
  }

  protected onToggleDesktopCollapse(): void {
    this.layoutService.toggleDesktopSidebar();
  }

  protected onCloseMobileDrawer(): void {
    this.layoutService.closeMobileDrawer(true);
  }

  protected onNavItemClick(): void {
    if (this.isMobileModalOpen()) {
      this.layoutService.closeMobileDrawer(false);
      setTimeout(() => {
        this.document.getElementById('main-content')?.focus();
      }, 0);
    }
  }

  @HostListener('keydown', ['$event'])
  protected onDrawerKeydown(event: KeyboardEvent): void {
    if (event.key !== 'Tab' || !this.isMobileModalOpen()) {
      return;
    }

    const container = this.sidebarAside()?.nativeElement;
    if (!container) {
      return;
    }

    const focusable = Array.from(container.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR));
    if (focusable.length === 0) {
      return;
    }

    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    const active = this.document.activeElement;

    if (event.shiftKey && active === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && active === last) {
      event.preventDefault();
      first.focus();
    }
  }

  private lockBodyScroll(): void {
    if (this.isBodyScrollLocked) {
      return;
    }
    this.previousBodyOverflow = this.document.body.style.overflow || null;
    this.renderer.setStyle(this.document.body, 'overflow', 'hidden');
    this.isBodyScrollLocked = true;
  }

  private restoreBodyScroll(): void {
    if (!this.isBodyScrollLocked) {
      return;
    }
    if (this.previousBodyOverflow !== null) {
      this.renderer.setStyle(this.document.body, 'overflow', this.previousBodyOverflow);
    } else {
      this.renderer.removeStyle(this.document.body, 'overflow');
    }
    this.previousBodyOverflow = null;
    this.isBodyScrollLocked = false;
  }
}
