import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { LayoutService } from '../services/layout.service';
import { PrivateFooterComponent } from './footer/private-footer.component';
import { PrivateHeaderComponent } from './header/private-header.component';
import { PrivateSidebarComponent } from './sidebar/private-sidebar.component';

/**
 * PrivateLayoutComponent
 *
 * Root shell for all authenticated enterprise modules.
 * Integrates PrivateSidebarComponent, PrivateHeaderComponent, Main Content Area,
 * and PrivateFooterComponent.
 */
@Component({
  selector: 'app-private-layout',
  imports: [RouterOutlet, PrivateSidebarComponent, PrivateHeaderComponent, PrivateFooterComponent],
  templateUrl: './private-layout.component.html',
  styleUrl: './private-layout.component.scss',
})
export class PrivateLayoutComponent {
  protected readonly layoutService = inject(LayoutService);
}
