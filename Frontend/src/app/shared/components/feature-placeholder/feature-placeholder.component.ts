import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { Observable } from 'rxjs';

interface PlaceholderRouteData {
  moduleName?: string;
  groupName?: string;
  isNotFound?: boolean;
}

/**
 * FeaturePlaceholderComponent
 *
 * Minimal route-data-driven placeholder used solely to verify the Private Layout
 * shell and navigation routes before individual business modules are implemented.
 */
@Component({
  selector: 'app-feature-placeholder',
  imports: [],
  templateUrl: './feature-placeholder.component.html',
  styleUrl: './feature-placeholder.component.scss',
})
export class FeaturePlaceholderComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly routeData = toSignal(this.route.data as Observable<PlaceholderRouteData>, {
    initialValue: {} as PlaceholderRouteData,
  });

  protected readonly moduleName = computed(() => this.routeData().moduleName ?? 'Layout Preview');
  protected readonly groupName = computed(() => this.routeData().groupName ?? '');
  protected readonly isNotFound = computed(() => Boolean(this.routeData().isNotFound));
}
