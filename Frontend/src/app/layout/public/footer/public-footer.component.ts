import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * PublicFooterComponent
 *
 * Minimal, responsive footer for the Public Layout shell.
 * Deliberately excludes unverified legal links, fake badges, and hardcoded versions.
 */
@Component({
  selector: 'app-public-footer',
  imports: [],
  templateUrl: './public-footer.component.html',
  styleUrl: './public-footer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicFooterComponent {
  protected readonly currentYear = new Date().getFullYear();
}
