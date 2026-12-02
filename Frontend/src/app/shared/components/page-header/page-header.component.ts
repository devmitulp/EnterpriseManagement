import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * PageHeaderComponent
 *
 * Reusable module page header displaying an optional eyebrow, semantic h1 title,
 * optional subtitle, and a projected `[pageActions]` toolbar slot.
 */
@Component({
  selector: 'app-page-header',
  imports: [],
  templateUrl: './page-header.component.html',
  styleUrl: './page-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageHeaderComponent {
  readonly title = input.required<string>();
  readonly subtitle = input<string>('');
  readonly eyebrow = input<string>('');
}
