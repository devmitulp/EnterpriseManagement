import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IconDefinition } from '@fortawesome/fontawesome-svg-core';
import { ButtonDirective } from 'primeng/button';

/**
 * StateFeedbackComponent
 *
 * Standardized Empty and Error state container with accessible live-region semantics
 * and optional action button (minimum 44px touch target on mobile).
 */
@Component({
  selector: 'app-state-feedback',
  imports: [FaIconComponent, ButtonDirective],
  templateUrl: './state-feedback.component.html',
  styleUrl: './state-feedback.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StateFeedbackComponent {
  readonly variant = input<'empty' | 'error'>('empty');
  readonly title = input.required<string>();
  readonly message = input<string>('');
  readonly icon = input<IconDefinition | null>(null);
  readonly actionLabel = input<string>('');

  readonly actionClick = output<void>();
}
