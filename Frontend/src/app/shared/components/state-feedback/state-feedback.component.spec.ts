import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { LoadingSkeletonComponent } from '../loading-skeleton/loading-skeleton.component';
import { StateFeedbackComponent } from './state-feedback.component';

describe('StateFeedbackComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StateFeedbackComponent],
    }).compileComponents();
  });

  it('uses role="status" for empty variant and role="alert" for error variant', () => {
    const fixture = TestBed.createComponent(StateFeedbackComponent);
    fixture.componentRef.setInput('title', 'No records found');
    fixture.componentRef.setInput('variant', 'empty');
    fixture.detectChanges();

    const section: HTMLElement | null = fixture.nativeElement.querySelector('section');
    expect(section?.getAttribute('role')).toBe('status');

    fixture.componentRef.setInput('variant', 'error');
    fixture.detectChanges();
    expect(section?.getAttribute('role')).toBe('alert');
  });

  it('emits actionClick when action button is clicked', () => {
    const fixture = TestBed.createComponent(StateFeedbackComponent);
    fixture.componentRef.setInput('title', 'Failed to load');
    fixture.componentRef.setInput('variant', 'error');
    fixture.componentRef.setInput('actionLabel', 'Retry');
    const spy = vi.fn();
    fixture.componentInstance.actionClick.subscribe(spy);
    fixture.detectChanges();

    const btn: HTMLButtonElement | null = fixture.nativeElement.querySelector('button');
    expect(btn).not.toBeNull();
    btn?.click();
    expect(spy).toHaveBeenCalledTimes(1);
  });
});

describe('LoadingSkeletonComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoadingSkeletonComponent],
    }).compileComponents();
  });

  it('applies aria-busy on container, aria-hidden on skeletons, and single status region', () => {
    const fixture = TestBed.createComponent(LoadingSkeletonComponent);
    fixture.componentRef.setInput('variant', 'table');
    fixture.componentRef.setInput('rows', 3);
    fixture.detectChanges();

    const root: HTMLElement | null = fixture.nativeElement.querySelector('.loading-skeleton');
    expect(root?.getAttribute('aria-busy')).toBe('true');

    const status: HTMLElement | null = fixture.nativeElement.querySelector('[role="status"]');
    expect(status?.getAttribute('aria-live')).toBe('polite');
    expect(status?.textContent?.trim()).toBe('Loading content');

    const decorative: HTMLElement | null =
      fixture.nativeElement.querySelector('[aria-hidden="true"]');
    expect(decorative).not.toBeNull();
    // 1 header skeleton + 3 row skeletons = 4
    expect(decorative?.querySelectorAll('p-skeleton').length).toBe(4);
  });
});
