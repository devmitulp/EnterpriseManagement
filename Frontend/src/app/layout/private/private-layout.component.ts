import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { PrivateFooterComponent } from './footer/private-footer.component';

/**
 * PrivateLayoutComponent
 *
 * Root shell for all authenticated enterprise modules.
 * Preserves dedicated integration slots for PrivateSidebarComponent (Phase 1.3.3)
 * and PrivateHeaderComponent (Phase 1.3.4).
 */
@Component({
  selector: 'app-private-layout',
  imports: [RouterOutlet, PrivateFooterComponent],
  templateUrl: './private-layout.component.html',
  styleUrl: './private-layout.component.scss',
})
export class PrivateLayoutComponent {}
