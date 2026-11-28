import { Component } from '@angular/core';

/**
 * PrivateFooterComponent
 *
 * Reusable operational footer for the private enterprise application shell.
 * Deliberately excludes unverified live health indicators and hardcoded versions.
 */
@Component({
  selector: 'app-private-footer',
  imports: [],
  templateUrl: './private-footer.component.html',
  styleUrl: './private-footer.component.scss',
})
export class PrivateFooterComponent {
  protected readonly currentYear = new Date().getFullYear();
}
