import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Skeleton } from 'primeng/skeleton';

/**
 * LoadingSkeletonComponent
 *
 * Standardized PrimeNG Skeleton loading placeholder supporting card, table, and list
 * variants with accessible `aria-busy` and non-repetitive screen-reader announcements.
 */
@Component({
  selector: 'app-loading-skeleton',
  imports: [Skeleton],
  templateUrl: './loading-skeleton.component.html',
  styleUrl: './loading-skeleton.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoadingSkeletonComponent {
  readonly variant = input<'card' | 'table' | 'list'>('card');
  readonly rows = input<number>(4);
  readonly loadingLabel = input<string>('Loading content');

  protected readonly rowItems = computed(() =>
    Array.from({ length: Math.max(1, this.rows()) }, (_, index) => index),
  );
}
