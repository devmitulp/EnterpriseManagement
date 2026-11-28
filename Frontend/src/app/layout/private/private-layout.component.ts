import { Component, DestroyRef, effect, ElementRef, inject, viewChild } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faBars } from '@fortawesome/free-solid-svg-icons';
import { LayoutService } from '../services/layout.service';
import { PrivateFooterComponent } from './footer/private-footer.component';
import { PrivateSidebarComponent } from './sidebar/private-sidebar.component';

/**
 * PrivateLayoutComponent
 *
 * Root shell for all authenticated enterprise modules.
 * Integrates PrivateSidebarComponent, Main Content Area, and PrivateFooterComponent,
 * while preserving the dedicated integration slot for PrivateHeaderComponent (Phase 1.3.4).
 */
@Component({
  selector: 'app-private-layout',
  imports: [RouterOutlet, PrivateSidebarComponent, PrivateFooterComponent, FaIconComponent],
  templateUrl: './private-layout.component.html',
  styleUrl: './private-layout.component.scss',
})
export class PrivateLayoutComponent {
  protected readonly layoutService = inject(LayoutService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly mobileMenuTrigger =
    viewChild<ElementRef<HTMLButtonElement>>('mobileMenuTrigger');

  protected readonly faBars = faBars;

  constructor() {
    effect(() => {
      this.layoutService.registerMobileTrigger(this.mobileMenuTrigger()?.nativeElement ?? null);
    });

    this.destroyRef.onDestroy(() => {
      this.layoutService.registerMobileTrigger(null);
    });
  }

  protected onOpenMobileDrawer(): void {
    this.layoutService.openMobileDrawer();
  }
}
