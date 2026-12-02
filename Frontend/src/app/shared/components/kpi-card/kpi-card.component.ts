import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IconDefinition } from '@fortawesome/fontawesome-svg-core';
import { Skeleton } from 'primeng/skeleton';
import { StatusBadgeComponent } from '@shared/components/status-badge/status-badge.component';
import { UiTone } from '@shared/models/ui-feedback.model';

/**
 * KpiCardComponent
 *
 * Reusable executive metric card with optional Font Awesome icon, trend badge,
 * and PrimeNG Skeleton loading state.
 */
@Component({
  selector: 'app-kpi-card',
  imports: [FaIconComponent, Skeleton, StatusBadgeComponent],
  templateUrl: './kpi-card.component.html',
  styleUrl: './kpi-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class KpiCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly icon = input<IconDefinition | null>(null);
  readonly trendText = input<string>('');
  readonly trendTone = input<UiTone>('neutral');
  readonly loading = input<boolean>(false);
}
