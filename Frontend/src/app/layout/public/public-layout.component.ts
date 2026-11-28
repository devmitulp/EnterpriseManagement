import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { PublicFooterComponent } from './footer/public-footer.component';
import { PublicHeaderComponent } from './header/public-header.component';

/**
 * PublicLayoutComponent
 *
 * Independent shell for unauthenticated public experiences and cross-cutting
 * not-found / error routes. Never renders Private Sidebar, Header, or Footer.
 */
@Component({
  selector: 'app-public-layout',
  imports: [RouterOutlet, PublicHeaderComponent, PublicFooterComponent],
  templateUrl: './public-layout.component.html',
  styleUrl: './public-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicLayoutComponent {}
