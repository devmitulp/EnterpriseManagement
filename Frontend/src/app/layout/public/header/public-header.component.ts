import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  HostListener,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faCheck } from '@fortawesome/free-solid-svg-icons';
import { Tooltip } from 'primeng/tooltip';

type SupportedLanguageCode = 'EN' | 'ES';

interface PublicLanguageOption {
  readonly code: SupportedLanguageCode;
  readonly name: string;
  readonly flagSrc: string;
  readonly flagWidth: number;
  readonly flagHeight: number;
}

const PUBLIC_LANGUAGE_OPTIONS: readonly PublicLanguageOption[] = [
  { code: 'EN', name: 'English', flagSrc: 'assets/flags/gb.svg', flagWidth: 24, flagHeight: 12 },
  { code: 'ES', name: 'Español', flagSrc: 'assets/flags/es.svg', flagWidth: 21, flagHeight: 14 },
];

/**
 * PublicHeaderComponent
 *
 * Minimal, responsive header for the Public Layout shell.
 * Displays EnterpriseManagement branding and an accessible flag-only language selector.
 */
@Component({
  selector: 'app-public-header',
  imports: [RouterLink, FaIconComponent, Tooltip],
  templateUrl: './public-header.component.html',
  styleUrl: './public-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicHeaderComponent {
  private readonly elementRef = inject(ElementRef<HTMLElement>);

  private readonly langTrigger = viewChild<ElementRef<HTMLButtonElement>>('langTrigger');
  private readonly langMenu = viewChild<ElementRef<HTMLElement>>('langMenu');

  protected readonly faCheck = faCheck;
  protected readonly languageOptions = PUBLIC_LANGUAGE_OPTIONS;
  protected readonly isMenuOpen = signal<boolean>(false);
  protected readonly selectedLanguage = signal<SupportedLanguageCode>('EN');
  protected readonly currentLanguage = computed(
    () =>
      PUBLIC_LANGUAGE_OPTIONS.find((option) => option.code === this.selectedLanguage()) ??
      PUBLIC_LANGUAGE_OPTIONS[0]
  );

  @HostListener('document:click', ['$event'])
  protected onDocumentClick(event: MouseEvent): void {
    const target = event.target as Node | null;
    if (target && !this.elementRef.nativeElement.contains(target)) {
      this.isMenuOpen.set(false);
    }
  }

  @HostListener('document:keydown.escape')
  protected onEscapeKey(): void {
    if (this.isMenuOpen()) {
      this.isMenuOpen.set(false);
      this.langTrigger()?.nativeElement.focus();
    }
  }

  protected onToggleMenu(): void {
    const next = !this.isMenuOpen();
    this.isMenuOpen.set(next);

    if (next) {
      queueMicrotask(() => {
        const container = this.langMenu()?.nativeElement;
        if (!container) {
          return;
        }
        const checked = container.querySelector<HTMLElement>('[aria-checked="true"]');
        (checked ?? container.querySelector<HTMLElement>('[role="menuitemradio"]'))?.focus();
      });
    }
  }

  protected onTriggerKeydown(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' && !this.isMenuOpen()) {
      event.preventDefault();
      this.onToggleMenu();
    }
  }

  protected onMenuKeydown(event: KeyboardEvent): void {
    if (event.key === 'Tab') {
      this.isMenuOpen.set(false);
      return;
    }

    const container = this.langMenu()?.nativeElement;
    if (!container) {
      return;
    }

    const items = Array.from(container.querySelectorAll<HTMLElement>('[role="menuitemradio"]'));
    if (items.length === 0) {
      return;
    }

    const currentIndex = items.findIndex((item) => item === document.activeElement);

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      items[currentIndex >= 0 ? (currentIndex + 1) % items.length : 0].focus();
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      items[currentIndex > 0 ? currentIndex - 1 : items.length - 1].focus();
    } else if (event.key === 'Home') {
      event.preventDefault();
      items[0].focus();
    } else if (event.key === 'End') {
      event.preventDefault();
      items[items.length - 1].focus();
    }
  }

  protected onSelectLanguage(code: SupportedLanguageCode): void {
    this.selectedLanguage.set(code);
    this.isMenuOpen.set(false);
    this.langTrigger()?.nativeElement.focus();
  }
}
