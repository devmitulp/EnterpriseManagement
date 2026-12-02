import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subscription } from 'rxjs';
import { FormFieldComponent } from './form-field.component';

@Component({
  selector: 'app-test-form-host',
  imports: [ReactiveFormsModule, FormFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="form">
      <app-form-field
        #field="appFormField"
        label="Work Email"
        forId="work-email"
        hint="Use your corporate address"
        [control]="activeControl()"
        [customMessages]="customMessages()"
      >
        <input
          id="work-email"
          type="email"
          [formControl]="activeControl()"
          [attr.aria-invalid]="field.showError()"
          [attr.aria-describedby]="field.describedBy()"
        />
      </app-form-field>
    </form>
  `,
})
class TestFormHostComponent {
  readonly primaryControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.email],
  });
  readonly secondaryControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.minLength(5)],
  });
  readonly form = new FormGroup({
    email: this.primaryControl,
  });
  readonly activeControl = signal<FormControl<string>>(this.primaryControl);
  readonly customMessages = signal<Record<string, string>>({});
}

describe('FormFieldComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestFormHostComponent],
    }).compileComponents();
  });

  it('renders label, required indicator, and reactive ARIA bindings under OnPush without manual detectChanges', async () => {
    const fixture = TestBed.createComponent(TestFormHostComponent);
    fixture.autoDetectChanges(true);
    await fixture.whenStable();

    const host = fixture.componentInstance;
    const el: HTMLElement = fixture.nativeElement;

    const label = el.querySelector('label');
    const input = el.querySelector('input');
    expect(label?.getAttribute('for')).toBe('work-email');
    expect(el.querySelector('.form-field__required')).not.toBeNull();
    expect(input?.getAttribute('aria-invalid')).toBe('false');
    expect(input?.getAttribute('aria-describedby')).toBe('work-email-hint');

    // Touch invalid control -> error appears automatically under OnPush
    host.primaryControl.markAsTouched();
    await fixture.whenStable();

    const errorEl = el.querySelector('[role="alert"]');
    expect(errorEl?.textContent?.trim()).toBe('This field is required.');
    expect(input?.getAttribute('aria-invalid')).toBe('true');
    expect(input?.getAttribute('aria-describedby')).toBe('work-email-hint work-email-error');

    // Value/status update -> email error, then valid
    host.primaryControl.setValue('bad-email');
    host.primaryControl.markAsDirty();
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'Please enter a valid email address.',
    );

    host.customMessages.set({ email: 'Corporate email required.' });
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'Corporate email required.',
    );

    host.primaryControl.setValue('alex@enterprise.local');
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(input?.getAttribute('aria-invalid')).toBe('false');
  });

  it('unsubscribes from previous control when control input changes and on destroy', async () => {
    const fixture = TestBed.createComponent(TestFormHostComponent);
    fixture.autoDetectChanges(true);
    await fixture.whenStable();

    const host = fixture.componentInstance;
    const el: HTMLElement = fixture.nativeElement;

    const origSecondarySubscribe = host.secondaryControl.events.subscribe.bind(
      host.secondaryControl.events,
    );
    let activeSubscription!: Subscription;
    vi.spyOn(host.secondaryControl.events, 'subscribe').mockImplementation((...args) => {
      const sub = origSecondarySubscribe(...args);
      activeSubscription = sub;
      return sub;
    });

    // Replace control with secondaryControl (not required, minLength(5))
    host.activeControl.set(host.secondaryControl);
    await fixture.whenStable();

    expect(el.querySelector('.form-field__required')).toBeNull();
    expect(activeSubscription).toBeDefined();
    expect(activeSubscription.closed).toBe(false);

    // Mutating the previous control must NOT affect FormFieldComponent anymore
    host.primaryControl.setValue('');
    host.primaryControl.markAsTouched();
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')).toBeNull();

    // Validator-related update on active secondaryControl
    host.secondaryControl.setValue('abc');
    host.secondaryControl.markAsTouched();
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'Minimum length is 5 characters.',
    );

    host.secondaryControl.addValidators(Validators.required);
    host.secondaryControl.updateValueAndValidity();
    await fixture.whenStable();
    expect(el.querySelector('.form-field__required')).not.toBeNull();

    // Destruction releases active subscription
    fixture.destroy();
    expect(activeSubscription.closed).toBe(true);
  });
});
