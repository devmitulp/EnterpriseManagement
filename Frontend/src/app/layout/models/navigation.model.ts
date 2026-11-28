import { IconDefinition } from '@fortawesome/free-solid-svg-icons';

/**
 * Presentation-level navigation item configuration.
 *
 * NOTE: `visibilityKey` is strictly UI presentation metadata for future menu filtering.
 * It does NOT grant security access or replace backend authorization / route guards.
 */
export interface NavItem {
  readonly id: string;
  readonly label: string;
  readonly route: string;
  readonly icon: IconDefinition;
  readonly secondaryIcon?: string;
  readonly group: string;
  readonly visibilityKey?: string;
}

/**
 * Approved logical navigation group containing one or more module links.
 */
export interface NavGroup {
  readonly id: string;
  readonly header: string;
  readonly items: readonly NavItem[];
}

export type NavigationConfig = readonly NavGroup[];
