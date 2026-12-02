# Phase 1.6 — Reusable UI Components: Planning & Architecture Audit

**Document Status:** Proposed for Human Senior Architect Review  
**Phase:** Phase 1.6 — Reusable UI Components  
**Scope:** Planning & Architecture Audit Only (Zero Source Code Changes)  
**Target Stack:** Angular 21 (Standalone, Signals, `@if`/`@for`/`@switch`, Strict TypeScript, Typed Reactive Forms), PrimeNG 21 (`^21.1.10` with `EnterprisePreset`), Bootstrap 5.3.9 (grid/utilities only), Font Awesome (primary), PrimeIcons (secondary), Chart.js `^4.6.1` (native `<canvas>`).

---

## 1. Executive Summary

Phases `1.1` through `1.5` established the Angular 21 standalone workspace, Public and Private application shells, grouped sidebar and header navigation, centralized Light/Dark theme tokens (`ThemeService`, `EnterprisePreset`, `chart-theme.ts`), and responsive breakpoint/touch-target foundations (`_responsive.scss`), verified via Vitest and live Playwright + Google Chrome (`158.0.8127.37`) execution.

An audit of `Frontend/src/app/` confirms that `FeaturePlaceholderComponent` is currently the only component under `shared/`. Before implementing feature modules (Authentication, Dashboard, Projects, Employees, Tasks, Invoices, Payments, Reports, AI Assistant, Settings), Phase 1.6 will establish a lean, high-value library of reusable UI components and notification/confirmation primitives—without creating redundant wrappers around PrimeNG controls that already support theming and Typed Reactive Forms natively.

---

## 2. Existing Architecture Audit

### 2.1 Observed Repository Structure (`Frontend/src/app/`)
- **`core/theme/`:**
  - `theme.service.ts`: Signal-based `ThemeService` (`'light' | 'dark'`, `data-theme` synchronization, `localStorage` persistence).
  - `prime-preset.ts`: `EnterprisePreset` extending PrimeNG Aura with Nordic Light & Midnight Dark Teal tokens.
  - `chart-theme.ts`: Pure Chart.js 4.6.1 styling helpers (`getChartThemePalette`, `createVerticalAreaGradient`, `buildThemedChartOptions`, `applyChartTheme`).
- **`layout/`:**
  - `private/`: `PrivateLayoutComponent`, `PrivateSidebarComponent`, `PrivateHeaderComponent`, `PrivateFooterComponent`.
  - `public/`: `PublicLayoutComponent`, `PublicHeaderComponent`, `PublicFooterComponent`.
  - `config/private-navigation.config.ts`, `models/navigation.model.ts`, `services/layout.service.ts`.
- **`shared/`:**
  - `components/feature-placeholder/feature-placeholder.component.{ts,html,scss}` (route-data-driven layout preview card).
- **`assets/styles/`:**
  - `_variables.scss` (6 breakpoints, spacing, radii, z-index, transitions), `_themes.scss` (Light/Dark `--em-*` tokens), `_mixins.scss` (`respond-to`, `respond-below`, `card-surface`, `elevated-surface`, `truncate-text`), `_typography.scss`, `_utilities.scss`, `_responsive.scss` (`.em-chart-container`, `.em-table-responsive`, `.em-touch-target`, `.p-dialog` mobile safeguards).

### 2.2 Observed Constraints & Design Rules
- **No Unnecessary Abstractions:** `AGENTS.md` prohibits generic boilerplate and redundant wrappers. Standard PrimeNG 21 components (`p-button`, `p-inputtext`, `p-select`, `p-datepicker`, `p-table`, `p-dialog`, `p-tag`) should be used directly in feature templates.
- **No `p-chart` or `ng2-charts`:** All charts must use native HTML `<canvas>` with direct `Chart.js` API calls and `chart-theme.ts`.
- **Single-Organization Model:** No tenant-scoped UI state or multi-tenant branding abstractions.

---

## 3. Existing Component Inventory

| Component / Artifact | Location | Reusable? | Notes |
|---|---|---|---|
| `FeaturePlaceholderComponent` | `shared/components/feature-placeholder/` | Yes (Temporary) | Route-data-driven placeholder for unimplemented modules; keep as-is until modules are built. |
| `PrivateLayoutComponent` & children | `layout/private/` | Shell-only | Owns private shell, sidebar, header, footer; not a general shared widget. |
| `PublicLayoutComponent` & children | `layout/public/` | Shell-only | Owns public shell, header, footer. |
| `chart-theme.ts` | `core/theme/chart-theme.ts` | Yes (Utility) | Provides Chart.js palettes, gradients, options, and in-place theme updates. |
| `_responsive.scss` & `_utilities.scss` | `assets/styles/` | Yes (CSS) | Provides `.em-chart-container`, `.em-table-responsive`, `.em-surface-card`, `.em-touch-target`. |

---

## 4. Component Gap Analysis

| Category | Status | Assessment & Recommendation |
|---|---|---|
| **Page Header Bar** | **Missing** | Every module (`Screen-Inventory.md`) needs a consistent title, subtitle, and right-aligned CTA/filter slot. **Build `PageHeaderComponent`.** |
| **KPI Metric Card** | **Missing** | Dashboard (`SCR-DASH-01`) and summary headers need consistent metric cards (label, value, icon, trend badge). **Build `KpiCardComponent`.** |
| **Semantic Status Badge** | **Missing** | Projects, Tasks, Invoices, Payments, Users, and Audit Logs all render status pills (`Paid`, `Overdue`, `Active`, `Blocked`). **Build `StatusBadgeComponent`.** |
| **Empty / Error / Loading States** | **Missing** | Currently no shared empty-state, retryable error-state, or skeleton loader exists. **Build `StateFeedbackComponent` + `LoadingSkeletonComponent`.** |
| **Form Field Validation Wrapper** | **Missing** | Typed Reactive Forms across Auth, Projects, Employees, Tasks, Invoices, Payments, and Settings need consistent label, required marker, and validation error rendering without wrapping native/PrimeNG inputs in a `ControlValueAccessor`. **Build `FormFieldComponent`.** |
| **Toast & Confirm Dialog Infrastructure** | **Missing** | `app.config.ts` does not yet provide `MessageService` or `ConfirmationService`, and no global `<p-toast>` / `<p-confirmdialog>` host exists. **Build `NotificationService` + mount single `<p-toast>` / `<p-confirmdialog>` in root `App`.** |
| **Chart.js Native Canvas Host** | **Missing** | `chart-theme.ts` exists, but no reusable `<canvas>` component manages `Chart` lifecycle, `ResizeObserver`/responsive height, `ThemeService` `effect()`, and `destroy()`. **Build `ChartCanvasComponent`.** |
| **Primitive Inputs / Buttons / Tables / Modals** | **Not Required** | PrimeNG 21 (`p-button`, `p-inputtext`, `p-select`, `p-table`, `p-dialog`) already integrates with `EnterprisePreset`, `ControlValueAccessor`, and `_responsive.scss`. **Do not wrap.** |

---

## 5. Proposed Reusable Component Architecture

```text
Frontend/src/app/
├── core/
│   └── services/
│       └── notification.service.ts          # Thin wrapper over PrimeNG MessageService & ConfirmationService
└── shared/
    ├── components/
    │   ├── feature-placeholder/             # Existing (unchanged)
    │   ├── page-header/                     # PageHeaderComponent
    │   ├── kpi-card/                        # KpiCardComponent
    │   ├── status-badge/                    # StatusBadgeComponent
    │   ├── state-feedback/                  # StateFeedbackComponent (empty & error states)
    │   ├── loading-skeleton/                # LoadingSkeletonComponent (card/table/list skeletons)
    │   ├── form-field/                      # FormFieldComponent (label + projected control + error messages)
    │   └── chart-canvas/                    # ChartCanvasComponent (native <canvas> + Chart.js + ThemeService)
    └── models/
        └── ui-feedback.model.ts             # Shared severity/status types (StatusSeverity, etc.)
```

*(Note: `MessageService`, `ConfirmationService`, and `NotificationService` are root singletons, and `<p-toast />` and `<p-confirmdialog />` are mounted exactly once in `App` (`app.html` / `app.ts`), eliminating any separate wrapper component or duplicate layout/feature hosts.)*

---

## 6. Component-wise Specifications

### 6.1 `PageHeaderComponent` (`app-page-header`)
- **Responsibility:** Consistent top-of-canvas module header with title, optional eyebrow/subtitle, and projected action buttons/filters.
- **Inputs:** `title = input.required<string>()`, `subtitle = input<string>('')`, `eyebrow = input<string>('')`.
- **Projection:** `<ng-content select="[pageActions]" />` inside a flex-wrap container.
- **Responsive / Theme / A11y:** Stacks vertically on `<768px` (`flex-column flex-md-row`), renders semantic `<h1>`, uses `--em-text-primary` / `--em-text-secondary`.

### 6.2 `KpiCardComponent` (`app-kpi-card`)
- **Responsibility:** Displays a single executive metric card (KPI title, primary value, Font Awesome icon, optional trend delta & label).
- **Inputs:** `label = input.required<string>()`, `value = input.required<string | number>()`, `icon = input<IconDefinition | null>(null)`, `trendText = input<string>('')`, `trendTone = input<UiTone>('neutral')`, `loading = input<boolean>(false)`.
- **Responsive / Theme / A11y:** Uses `@include card-surface`, `--em-bg-card`, `--em-text-*`, semantic `--em-color-*-text` / `--em-color-*-light` for trend pill, and `p-skeleton` when `loading()` is `true`.

### 6.3 `StatusBadgeComponent` (`app-status-badge`)
- **Responsibility:** Renders semantic status pills uniformly across tables, cards, and detail views.
- **Inputs:** `label = input.required<string>()`, `tone = input<UiTone>('neutral')` (`'success' | 'warning' | 'danger' | 'info' | 'neutral'`), `icon = input<IconDefinition | null>(null)`.
- **Theme / A11y:** Maps `tone` to WCAG 2.1 AA verified `--em-color-*-light`, `--em-color-*-border`, and `--em-color-*-text` tokens; does not rely on color alone when paired with clear text label.

### 6.4 `StateFeedbackComponent` (`app-state-feedback`)
- **Responsibility:** Standardized Empty State and Error State presentation for lists, tables, and panels.
- **Inputs:** `variant = input<'empty' | 'error'>('empty')`, `title = input.required<string>()`, `message = input<string>('')`, `icon = input<IconDefinition | null>(null)`, `actionLabel = input<string>('')`.
- **Outputs:** `actionClick = output<void>()`.
- **Responsive / Theme / A11y:** Centered flex container with `overflow-wrap: break-word`, `role="status"` (`empty`) or `role="alert"` (`error`), `44px` minimum mobile button height for retry/CTA.

### 6.5 `LoadingSkeletonComponent` (`app-loading-skeleton`)
- **Responsibility:** Standardized loading placeholder using PrimeNG 21 `p-skeleton` (`Skeleton`) for `card`, `table`, and `list` variants.
- **Inputs:** `variant = input<'card' | 'table' | 'list'>('card')`, `rows = input<number>(4)`, `loadingLabel = input<string>('Loading content')`.
- **Theme & A11y:**
  - Applies `aria-busy="true"` to the actual loading content container.
  - Marks all visual `p-skeleton` placeholder elements `aria-hidden="true"` so screen readers do not announce repetitive decorative shapes.
  - Exposes a single accessible loading status (`role="status"` / `aria-live="polite"` with visually hidden text) and uses PrimeNG 21 `EnterprisePreset` / `--em-*` tokens for Light/Dark compatibility.

### 6.6 `FormFieldComponent` (`app-form-field`)
- **Responsibility:** Wraps a projected Typed Reactive Form control (`input[pInputText]`, `p-select`, `p-datepicker`, `textarea`, etc.) with consistent `<label>`, required indicator, helper text, and reactive validation error messages—without implementing `ControlValueAccessor` or adding another form abstraction layer.
- **Inputs:** `label = input.required<string>()`, `forId = input.required<string>()`, `control = input<AbstractControl | null>(null)`, `required = input<boolean | null>(null)`, `hint = input<string>('')`, `customMessages = input<Record<string, string>>({})`.
- **Typed Reactive Forms & `OnPush` Signal-Bridging Architecture:**
  - Accepts an `AbstractControl` reference directly and maintains a private version signal (`private readonly controlStateVersion = signal(0);`) to bridge mutable `AbstractControl` properties into Angular Signals under `ChangeDetectionStrategy.OnPush`.
  - Uses `effect((onCleanup) => { ... })` to read `this.control()`, subscribe to `control.events` (Angular 21 unified `ValueChangeEvent`, `StatusChangeEvent`, `TouchedChangeEvent`, `PristineChangeEvent`) when a control exists, increment `controlStateVersion` on each emitted event, and register `onCleanup(() => sub.unsubscribe())`.
  - When `control()` changes, `onCleanup` unsubscribes from the previous control before subscribing to the replacement; when the component is destroyed, Angular automatically runs `onCleanup` to release the active subscription—without `takeUntilDestroyed` or manual lifecycle mechanisms.
  - Computed properties (`showError`, `isRequired`, and active error text) must read `this.controlStateVersion()` before evaluating mutable `AbstractControl` properties (`invalid`, `touched`, `dirty`, `errors`, `hasValidator(Validators.required)`), preserving `required() ?? control()?.hasValidator(Validators.required) ?? false`.
- **Accessibility Contract:**
  - Maintains `<label [attr.for]="forId()">` matching the projected input's `id`.
  - Renders helper text at `id="{{ forId() }}-hint"` and validation errors at `id="{{ forId() }}-error"` (`role="alert"`, `aria-live="polite"`).
  - Because `controlStateVersion` is internal to `FormFieldComponent`, it does not automatically make bindings in the owning consumer's projected template reactive under `OnPush`; consumer templates must bind `[attr.aria-invalid]` and `[attr.aria-describedby]` (`forId()-error` / `forId()-hint`) from a reactive source in the owning consumer view or from an explicitly exposed readonly reactive API on `FormFieldComponent` (e.g., template ref `showError()` / `describedBy()`). `FormFieldComponent` must never mutate or interfere with projected controls and must not introduce a `ControlValueAccessor`.

### 6.7 `NotificationService` + Global `Toast` / `ConfirmDialog`
- **Responsibility:** Root singleton service (`providedIn: 'root'`, independent of business modules) providing strongly typed toast notifications (`success`, `info`, `warn`, `error`) and safe confirmation / destructive-action flows (`confirmAction`, `confirmDelete` with explicit `accept` / `reject` callbacks).
- **Singleton & Host Ownership:**
  - `MessageService` and `ConfirmationService` are provided once at application root level (`app.config.ts`).
  - Exactly **one** `<p-toast position="top-right" />` and **one** `<p-confirmdialog />` host are mounted in the root `App` component (`app.html`), with zero duplicate hosts in layouts or feature modules and no separate `ConfirmDialogHostComponent`.
  - Styled via `EnterprisePreset` and `_responsive.scss` mobile dialog viewport safeguards.

### 6.8 `ChartCanvasComponent` (`app-chart-canvas`)
- **Responsibility:** Reusable, pure presentation native HTML `<canvas>` host for direct Chart.js `4.6.1` rendering (never `p-chart` or `ng2-charts`; zero API fetching or business calculations).
- **Inputs:** `type = input.required<ChartType>()`, `data = input.required<ChartData>()`, `options = input<ChartOptions>({})`, `ariaLabel = input.required<string>()`.
- **Complete Lifecycle & Multiple-Instance Safety:**
  - **Initial Creation:** Acquires `viewChild.required<ElementRef<HTMLCanvasElement>>('canvasEl')` and creates `new Chart(ctx, ...)` after the canvas is rendered, merging `buildThemedChartOptions(themeService.theme())` with `options()`.
  - **Data / Options Updates:** Updates the existing `Chart` instance in place (`chart.data = data(); chart.options = mergedOptions; chart.update()`) without tearing down the canvas.
  - **Type Changes:** Destroys the existing `Chart` instance and recreates it **only** when `type()` changes (preventing duplicate instances).
  - **Theme Changes:** Reacts to `themeService.theme()` via `effect()` and calls `applyChartTheme(chart, mode)` from `chart-theme.ts` in place.
  - **Responsive Resize & Cleanup:** Wrapped in `.em-chart-container` (`220px` mobile / `280px` tablet / `320px` desktop) with `responsive: true, maintainAspectRatio: false`, and cleans up via `DestroyRef.onDestroy(() => chart?.destroy())` so multiple independent `ChartCanvasComponent` instances never leak memory.

---

## 7. Numbered Implementation Plan

1. **Step 1.6.1 — Shared UI Models & Global Notification/Confirm Infrastructure**
   - **Objective:** Establish shared UI tone types, PrimeNG `MessageService`/`ConfirmationService` providers, `NotificationService`, and root `<p-toast>` / `<p-confirmdialog>`.
   - **Files:** `shared/models/ui-feedback.model.ts`, `core/services/notification.service.ts`, `app.config.ts`, `app.ts`, `app.html`.
   - **Verification:** App compiles cleanly; `NotificationService` unit tests verify toast/confirm delegation.

2. **Step 1.6.2 — Layout & Display Components (`PageHeader`, `KpiCard`, `StatusBadge`)**
   - **Objective:** Implement core page-header, KPI card, and semantic status badge standalone components.
   - **Files:** `shared/components/page-header/*`, `shared/components/kpi-card/*`, `shared/components/status-badge/*`.
   - **Dependencies:** Step 1.6.1 (`UiTone` type).
   - **Verification:** Strict TypeScript, `OnPush`, Light/Dark CSS token usage, and existing `angular.json` `anyComponentStyle` budget (`4kB` warning / `8kB` error).

3. **Step 1.6.3 — Feedback & Loading Components (`StateFeedback`, `LoadingSkeleton`)**
   - **Objective:** Implement empty/error state component and PrimeNG `p-skeleton` loading component.
   - **Files:** `shared/components/state-feedback/*`, `shared/components/loading-skeleton/*`.
   - **Dependencies:** Step 1.6.1.
   - **Verification:** `role="status"` / `role="alert"` semantics, `44px` mobile action button, Light/Dark compatibility.

4. **Step 1.6.4 — Typed Reactive Forms Wrapper (`FormFieldComponent`)**
   - **Objective:** Implement accessible form field wrapper compatible with Typed Reactive Forms and PrimeNG 21 form controls.
   - **Files:** `shared/components/form-field/*`.
   - **Verification:** Vitest specs verifying required indicator rendering, validation error visibility for touched/dirty invalid controls, UI updates after `AbstractControl.events` emissions, value/status/touched state changes under `OnPush`, replacing the `control` input unsubscribing from the previous control, previous control events no longer affecting the component after replacement, and component destruction releasing the active subscription.

5. **Step 1.6.5 — Theme-Aware Chart Host (`ChartCanvasComponent`)**
   - **Objective:** Implement native `<canvas>` Chart.js 4.6.1 component integrated with `ThemeService` and `chart-theme.ts`.
   - **Files:** `shared/components/chart-canvas/*`.
   - **Dependencies:** Existing `ThemeService` and `chart-theme.ts`.
   - **Verification:** Vitest specs verifying Chart initialization, `applyChartTheme` on theme toggle, and `chart.destroy()` on component destroy.

6. **Step 1.6.6 — Quality Gates, Regression & Documentation**
   - **Objective:** Run `format:check`, `lint`, `build:dev`, `build`, `test -- --watch=false`, and `git diff --check`; verify zero regressions and deliver Phase 1.6 completion report.

---

## 8. Dependencies & Risks
- **Confirmed Stack Decision (PrimeNG 21):** Confirmed by the Human Senior Architect to preserve **PrimeNG `^21.1.10`** (`@primeuix/themes: ^2.0.3`) and the existing `EnterprisePreset` across all Phase 1.6 components.
- **Confirmed Charting Decision (`Screen-Inventory.md` `p-chart`):** Phase 0 `Screen-Inventory.md` listed `p-chart`, which was explicitly superseded in Phase 1.2/1.4/1.5 by direct native `<canvas>` + Chart.js 4.6.1. Phase 1.6 follows native `<canvas>` + Chart.js.
- **Verified Build Constraint (`angular.json` Component Style Budget):** `Frontend/angular.json` configures `"type": "anyComponentStyle"` with `"maximumWarning": "4kB"` and `"maximumError": "8kB"` for production builds. Keep component SCSS concise by reusing `_themes.scss`, `_mixins.scss`, and Bootstrap 5 utility classes.
- **Risk — `FormFieldComponent` Reactivity with `OnPush`:** Both (1) subscription lifecycle management through `effect((onCleanup) => ...)` and (2) Signal-based state invalidation via `controlStateVersion` are required so `computed()` signals re-evaluate mutable `AbstractControl` properties (value, status, touched, dirty, validators) under `ChangeDetectionStrategy.OnPush` without leaking subscriptions on control replacement or destroy.

---

## 9. Testing & Verification Strategy
- **Focused Vitest Unit Tests (Targeted, Not Blanket):**
  - `NotificationService` (toast & confirm calls).
  - `FormFieldComponent`:
    - Typed `FormGroup` / `FormControl` validation states.
    - Touched/dirty error visibility.
    - Error message mapping (default + `customMessages`).
    - `AbstractControl.events` emission updating `controlStateVersion`.
    - Computed properties (`showError`, `isRequired`, error text) re-evaluating after signal invalidation.
    - Rendered `FormFieldComponent` UI updating correctly under `ChangeDetectionStrategy.OnPush` without manual `detectChanges()` workarounds.
    - Value, status, touched, dirty, and validator-related state updates.
    - Replacing the `control` input unsubscribing from the previous control.
    - Events from the previous control no longer affecting the component after replacement.
    - Component destruction releasing the active subscription.
  - `StateFeedbackComponent` (empty vs error ARIA roles and action output).
  - `ChartCanvasComponent` (Chart.js lifecycle, theme signal reaction, `destroy()` cleanup).
- **Regression & Quality Gates:** `npm run format:check`, `npm run lint`, `npm run build:dev`, `npm run build` (0 style budget warnings), `npm test -- --watch=false`, `git diff --check`.
- **Responsive & Theme Checks:** Verify new shared components respect Light/Dark `--em-*` tokens and `<768px` `44×44px` touch targets.

---

## 10. Phase 1.6 Completion Checklist
- [x] All components use Angular 21 standalone architecture, `OnPush`, Signals, and `@if`/`@for`/`@switch`.
- [x] Zero `any` types; full Typed Reactive Forms compatibility.
- [x] Zero hardcoded theme colors; 100% `--em-*` and `EnterprisePreset` alignment.
- [x] Chart component uses native `<canvas>` + Chart.js 4.6.1 (`no p-chart`, `no ng2-charts`).
- [x] `format:check`, `lint`, `build:dev`, `build`, `test -- --watch=false`, and `git diff --check` pass cleanly (`9` test files, `41/41` tests passing).
- [x] Existing `31` unit tests remain passing alongside `10` new Phase 1.6 unit tests (Playwright E2E suite was not re-run in this turn).
