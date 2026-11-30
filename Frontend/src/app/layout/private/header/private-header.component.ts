import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  HostListener,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import {
  faBars,
  faBell,
  faBrain,
  faCheck,
  faChevronDown,
  faChevronRight,
  faCircleUser,
  faIndent,
  faMagnifyingGlass,
  faMoon,
  faOutdent,
  faSun,
} from '@fortawesome/free-solid-svg-icons';
import { Tooltip } from 'primeng/tooltip';
import { filter, map, startWith } from 'rxjs';
import { ThemeService } from '@core/theme/theme.service';
import { PRIVATE_NAVIGATION_GROUPS } from '../../config/private-navigation.config';
import { LayoutService } from '../../services/layout.service';

export type HeaderMenuType = 'language' | 'notifications' | 'profile' | null;
export type SupportedLanguageCode = 'EN' | 'ES';

interface BreadcrumbContext {
  readonly group: string;
  readonly page: string;
}

interface LanguageOption {
  readonly code: SupportedLanguageCode;
  readonly name: string;
  readonly flagSrc: string;
  readonly flagWidth: number;
  readonly flagHeight: number;
}

const LANGUAGE_OPTIONS: readonly LanguageOption[] = [
  { code: 'EN', name: 'English', flagSrc: 'assets/flags/gb.svg', flagWidth: 24, flagHeight: 12 },
  { code: 'ES', name: 'Español', flagSrc: 'assets/flags/es.svg', flagWidth: 21, flagHeight: 14 },
];

const MENU_ITEM_SELECTOR = '[role="menuitem"], [role="menuitemradio"]';

/**
 * PrivateHeaderComponent
 *
 * Sticky 64px enterprise header for the Private Application Shell.
 * Owns desktop sidebar toggle, mobile drawer trigger, route-driven breadcrumbs,
 * and accessible UI entry points for search, AI Assistant, language, notifications, theme, and account.
 */
@Component({
  selector: 'app-private-header',
  imports: [RouterLink, FaIconComponent, Tooltip],
  templateUrl: './private-header.component.html',
  styleUrl: './private-header.component.scss',
})
export class PrivateHeaderComponent {
  protected readonly layoutService = inject(LayoutService);
  protected readonly themeService = inject(ThemeService);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private readonly destroyRef = inject(DestroyRef);

  private readonly mobileMenuTrigger =
    viewChild<ElementRef<HTMLButtonElement>>('mobileMenuTrigger');
  private readonly langTrigger = viewChild<ElementRef<HTMLButtonElement>>('langTrigger');
  private readonly notifTrigger = viewChild<ElementRef<HTMLButtonElement>>('notifTrigger');
  private readonly profileTrigger = viewChild<ElementRef<HTMLButtonElement>>('profileTrigger');
  private readonly activeDropdown = viewChild<ElementRef<HTMLElement>>('activeDropdown');

  protected readonly faBars = faBars;
  protected readonly faOutdent = faOutdent;
  protected readonly faIndent = faIndent;
  protected readonly faChevronRight = faChevronRight;
  protected readonly faChevronDown = faChevronDown;
  protected readonly faCheck = faCheck;
  protected readonly faMagnifyingGlass = faMagnifyingGlass;
  protected readonly faBrain = faBrain;
  protected readonly faBell = faBell;
  protected readonly faMoon = faMoon;
  protected readonly faSun = faSun;
  protected readonly faCircleUser = faCircleUser;

  protected readonly languageOptions = LANGUAGE_OPTIONS;
  protected readonly activeMenu = signal<HeaderMenuType>(null);
  protected readonly selectedLanguage = signal<SupportedLanguageCode>('EN');
  protected readonly currentLanguage = computed(
    () =>
      LANGUAGE_OPTIONS.find((option) => option.code === this.selectedLanguage()) ??
      LANGUAGE_OPTIONS[0],
  );
  protected readonly isMobileSearchOpen = signal<boolean>(false);

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  protected readonly breadcrumb = computed<BreadcrumbContext>(() => {
    const urlPath = this.currentUrl().split('?')[0].split('#')[0];

    for (const group of PRIVATE_NAVIGATION_GROUPS) {
      const matchedItem = group.items.find(
        (item) => urlPath === item.route || urlPath.startsWith(`${item.route}/`),
      );
      if (matchedItem) {
        return { group: group.header, page: matchedItem.label };
      }
    }

    let deepestRoute = this.activatedRoute;
    while (deepestRoute.firstChild) {
      deepestRoute = deepestRoute.firstChild;
    }
    const routeData = deepestRoute.snapshot.data;
    const group = (routeData['groupName'] as string | undefined) ?? 'Application';
    const page = (routeData['moduleName'] as string | undefined) ?? 'Workspace';
    return { group, page };
  });

  constructor() {
    effect(() => {
      this.layoutService.registerMobileTrigger(this.mobileMenuTrigger()?.nativeElement ?? null);
    });

    effect(() => {
      if (!this.layoutService.isMobileViewport() && this.isMobileSearchOpen()) {
        this.isMobileSearchOpen.set(false);
      }
    });

    this.destroyRef.onDestroy(() => {
      this.layoutService.registerMobileTrigger(null);
    });
  }

  @HostListener('document:click', ['$event'])
  protected onDocumentClick(event: MouseEvent): void {
    const target = event.target as Node | null;
    if (target && !this.elementRef.nativeElement.contains(target)) {
      this.activeMenu.set(null);
    }
  }

  @HostListener('document:keydown.escape')
  protected onEscapeKey(): void {
    const openMenu = this.activeMenu();
    if (openMenu !== null) {
      this.activeMenu.set(null);
      this.getTriggerForMenu(openMenu)?.focus();
    }
    if (this.isMobileSearchOpen()) {
      this.isMobileSearchOpen.set(false);
    }
  }

  protected onToggleDesktopSidebar(): void {
    this.layoutService.toggleDesktopSidebar();
  }

  protected onOpenMobileDrawer(): void {
    this.activeMenu.set(null);
    this.layoutService.openMobileDrawer();
  }

  protected onToggleMenu(menu: Exclude<HeaderMenuType, null>): void {
    const next = this.activeMenu() === menu ? null : menu;
    this.activeMenu.set(next);

    if (next === 'language' || next === 'profile') {
      queueMicrotask(() => {
        this.focusInitialMenuItem(next);
      });
    }
  }

  protected onTriggerKeydown(event: KeyboardEvent, menu: 'language' | 'profile'): void {
    if (event.key === 'ArrowDown' && this.activeMenu() !== menu) {
      event.preventDefault();
      this.onToggleMenu(menu);
    }
  }

  protected onMenuKeydown(event: KeyboardEvent): void {
    if (event.key === 'Tab') {
      this.activeMenu.set(null);
      return;
    }

    const container = this.activeDropdown()?.nativeElement;
    if (!container) {
      return;
    }

    const items = Array.from(container.querySelectorAll<HTMLElement>(MENU_ITEM_SELECTOR));
    if (items.length === 0) {
      return;
    }

    const currentIndex = items.findIndex((item) => item === document.activeElement);

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      const nextIndex = currentIndex >= 0 ? (currentIndex + 1) % items.length : 0;
      items[nextIndex].focus();
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      const prevIndex = currentIndex > 0 ? currentIndex - 1 : items.length - 1;
      items[prevIndex].focus();
    } else if (event.key === 'Home') {
      event.preventDefault();
      items[0].focus();
    } else if (event.key === 'End') {
      event.preventDefault();
      items[items.length - 1].focus();
    } else if (event.key === ' ' && document.activeElement instanceof HTMLAnchorElement) {
      event.preventDefault();
      document.activeElement.click();
    }
  }

  protected onSelectLanguage(code: SupportedLanguageCode): void {
    this.selectedLanguage.set(code);
    this.activeMenu.set(null);
    this.langTrigger()?.nativeElement.focus();
  }

  protected onToggleMobileSearch(): void {
    this.activeMenu.set(null);
    this.isMobileSearchOpen.update((open) => !open);
  }

  protected onCloseMenus(): void {
    this.activeMenu.set(null);
  }

  private focusInitialMenuItem(menu: 'language' | 'profile'): void {
    const container = this.activeDropdown()?.nativeElement;
    if (!container) {
      return;
    }
    if (menu === 'language') {
      const checked = container.querySelector<HTMLElement>('[aria-checked="true"]');
      if (checked) {
        checked.focus();
        return;
      }
    }
    container.querySelector<HTMLElement>(MENU_ITEM_SELECTOR)?.focus();
  }

  private getTriggerForMenu(menu: Exclude<HeaderMenuType, null>): HTMLButtonElement | undefined {
    switch (menu) {
      case 'language':
        return this.langTrigger()?.nativeElement;
      case 'notifications':
        return this.notifTrigger()?.nativeElement;
      case 'profile':
        return this.profileTrigger()?.nativeElement;
    }
  }
}
