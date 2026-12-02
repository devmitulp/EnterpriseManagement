import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IconDefinition } from '@fortawesome/fontawesome-svg-core';
import { UiTone } from '@shared/models/ui-feedback.model';

/**
 * StatusBadgeComponent
 *
 * Semantic status pill mapped to WCAG 2.1 AA theme tokens across Light and Dark modes.
 */
@Component({
  selector: 'app-status-badge',
  imports: [FaIconComponent],
  templateUrl: './status-badge.component.html',
  styleUrl: './status-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusBadgeComponent {
  readonly label = input.required<string>();
  readonly tone = input<UiTone>('neutral');
  readonly icon = input<IconDefinition | null>(null);
}
