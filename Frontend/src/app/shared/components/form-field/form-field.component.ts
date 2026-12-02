import { ChangeDetectionStrategy, Component, computed, effect, input, signal } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';

function resolveDefaultErrorMessage(
  errors: ValidationErrors,
  custom: Record<string, string>,
): string {
  const [firstKey] = Object.keys(errors);
  if (!firstKey) {
    return '';
  }

  if (custom[firstKey]) {
    return custom[firstKey];
  }

  const errorValue = errors[firstKey] as Record<string, unknown> | boolean | undefined;

  switch (firstKey) {
    case 'required':
      return 'This field is required.';
    case 'email':
      return 'Please enter a valid email address.';
    case 'minlength': {
      const len = typeof errorValue === 'object' && errorValue ? errorValue['requiredLength'] : '';
      return `Minimum length is ${String(len)} characters.`;
    }
    case 'maxlength': {
      const len = typeof errorValue === 'object' && errorValue ? errorValue['requiredLength'] : '';
      return `Maximum length is ${String(len)} characters.`;
    }
    case 'min': {
      const min = typeof errorValue === 'object' && errorValue ? errorValue['min'] : '';
      return `Minimum value is ${String(min)}.`;
    }
    case 'max': {
      const max = typeof errorValue === 'object' && errorValue ? errorValue['max'] : '';
      return `Maximum value is ${String(max)}.`;
    }
    case 'pattern':
      return 'Please enter a value matching the required format.';
    default:
      return 'Invalid value.';
  }
}

/**
 * FormFieldComponent
 *
 * Accessible Typed Reactive Forms field wrapper providing label, required indicator,
 * helper text, and Signal-reactive validation messages under OnPush without wrapping
 * projected controls in a ControlValueAccessor.
 */
@Component({
  selector: 'app-form-field',
  exportAs: 'appFormField',
  imports: [],
  templateUrl: './form-field.component.html',
  styleUrl: './form-field.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormFieldComponent {
  readonly label = input.required<string>();
  readonly forId = input.required<string>();
  readonly control = input<AbstractControl | null>(null);
  readonly required = input<boolean | null>(null);
  readonly hint = input<string>('');
  readonly customMessages = input<Record<string, string>>({});

  private readonly controlStateVersion = signal(0);

  readonly errorId = computed(() => `${this.forId()}-error`);
  readonly hintId = computed(() => `${this.forId()}-hint`);

  readonly showError = computed(() => {
    this.controlStateVersion();
    const ctrl = this.control();
    return Boolean(ctrl && ctrl.invalid && (ctrl.touched || ctrl.dirty));
  });

  readonly isRequired = computed(() => {
    this.controlStateVersion();
    const override = this.required();
    if (override !== null) {
      return override;
    }
    return this.control()?.hasValidator(Validators.required) ?? false;
  });

  readonly errorMessage = computed(() => {
    this.controlStateVersion();
    const ctrl = this.control();
    if (!this.showError() || !ctrl?.errors) {
      return '';
    }
    return resolveDefaultErrorMessage(ctrl.errors, this.customMessages());
  });

  readonly describedBy = computed(() => {
    const ids: string[] = [];
    if (this.hint()) {
      ids.push(this.hintId());
    }
    if (this.showError()) {
      ids.push(this.errorId());
    }
    return ids.length > 0 ? ids.join(' ') : null;
  });

  constructor() {
    effect((onCleanup) => {
      const ctrl = this.control();
      if (!ctrl) {
        return;
      }

      const subscription = ctrl.events.subscribe(() => {
        this.controlStateVersion.update((version) => version + 1);
      });

      onCleanup(() => {
        subscription.unsubscribe();
      });
    });
  }
}
