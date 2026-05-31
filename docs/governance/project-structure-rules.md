# Project Structure Rules — Angular Frontend

**Version:** 1.1
**Audience:** AI agents, developers, and code reviewers working on Angular frontend projects

---

## Purpose

This document defines explicit, machine-readable conventions for Angular frontend projects. It is organized in three tiers:

- **Tier 1 — Enforced.** Violations are bugs. PR must not merge with Tier 1 violations.
- **Tier 2 — Current standard.** Established patterns. Deviations require explicit justification in the PR description.
- **Tier 3 — Future conventions.** Target state. Not enforced today. Roadmap for upcoming stories.

AI agents must load this document before generating or modifying Angular code.

---

## Tier 1 — Enforced Rules

These rules are currently in effect across the codebase. Breaking any of them is a defect.

### T1.1 — Standalone Components Only

All components must be standalone. NgModules must not be used for new components.

```typescript
// Correct: standalone component (standalone: true is default in Angular 19+)
@Component({
  selector: 'app-example',
  imports: [ /* imported deps */ ],
  templateUrl: './example.component.html',
  styleUrl: './example.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExampleComponent {}

// Wrong: NgModule-based component
@NgModule({ declarations: [ExampleComponent], ... })  // DO NOT USE
```

### T1.2 — OnPush Change Detection

Every component must use `ChangeDetectionStrategy.OnPush`.

```typescript
// Correct
changeDetection: ChangeDetectionStrategy.OnPush

// Wrong
// Omitting changeDetection (defaults to Default)
```

### T1.3 — `inject()` for Dependency Injection

Use `inject()` function. Do not use constructor injection.

```typescript
// Correct
export class ExampleComponent {
  private readonly myService = inject(MyService);
}

// Wrong
export class ExampleComponent {
  constructor(private myService: MyService) {}
}
```

### T1.4 — Signals-First API

Use Angular signals APIs. Do not use decorator-based `@Input()`, `@Output()`, `@ViewChild()`, or `@ContentChild()`.

| Decorator (banned) | Signals replacement |
|---|---|
| `@Input()` | `input<T>()` / `input.required<T>()` |
| `@Output()` | `output<T>()` |
| `@ViewChild()` | `viewChild()` |
| `@ContentChild()` | `contentChild()` |

```typescript
// Correct
readonly title = input.required<string>();
readonly disabled = input<boolean>(false);
readonly statusClass = computed(() => this.disabled() ? 'muted' : 'active');

// Wrong
@Input() title: string;
@Input() disabled = false;
```

### T1.5 — Separate Template and Style Files

Use `templateUrl` and `styleUrl`. Do not use inline `template` or `styles` strings for components with non-trivial markup.

The only acceptable inline exception is a root component whose template is exclusively `<router-outlet />`.

```typescript
// Correct
templateUrl: './example.component.html',
styleUrl: './example.component.scss',

// Wrong (except for trivial root <router-outlet />)
template: '<div>inline content</div>',
styles: ['.foo { color: red; }'],
```

### T1.6 — Path Aliases

Use the project's configured path aliases for cross-module imports. Never use deep relative paths (`../../../../`) beyond the same feature or component folder.

```typescript
// Correct
import { MyService } from '@core/services/my-service';
import { SharedComponent } from '@shared/ui/shared-component/shared-component';

// Wrong
import { MyService } from '../../../../core/services/my-service';
```

### T1.7 — Consistent Selector Prefix

All component selectors must use the project's configured prefix (typically defined in `angular.json`).

```typescript
// Correct (with prefix "app")
selector: 'app-example-page'
selector: 'app-shared-component'

// Wrong
selector: 'example-page'
selector: 'some-random-prefix-component'
```

### T1.8 — TypeScript Strict Mode

All strict TypeScript flags must be active. Do not use `any` without explicit justification. Do not use `// @ts-ignore` or `// @ts-expect-error` unless accompanied by a comment explaining why.

```typescript
// Correct
readonly items: readonly MyItemType[];

// Wrong
readonly items: any;
// @ts-ignore
```

Minimum strict flags: `strict: true`, `noImplicitOverride: true`, `noImplicitReturns: true`, `noFallthroughCasesInSwitch: true`, `strictTemplates: true`, `strictInjectionParameters: true`, `strictInputAccessModifiers: true`.

### T1.9 — EditorConfig Formatting

The project's `.editorconfig` and `.prettierrc` formatting rules are mandatory:

- Consistent indentation (typically 2 spaces, no tabs)
- Single quotes for TypeScript strings (unless project convention says otherwise)
- Trailing whitespace trimmed
- Final newline at end of file

### T1.10 — Route Constant Naming

Feature route arrays must be exported as `UPPER_SNAKE_CASE` constants ending in `_ROUTES`. The root `app.routes.ts` exports `routes` (lowercase) as a configuration array consumed by `provideRouter()` — this is excluded from the rule because it is an app-config artifact, not a feature route module.

```typescript
// Correct (feature routes)
export const HOME_ROUTES: Routes = [ /* ... */ ];
export const ADMIN_ROUTES: Routes = [ /* ... */ ];

// Correct (root routes — config entry point, not a feature module)
export const routes: Routes = [ /* ... */ ];

// Wrong
export const homeRoutes: Routes = [ /* ... */ ];
export const admin_routes: Routes = [ /* ... */ ];
```

### T1.11 — Angular Material Mandatory + Tailwind-First Layout

Angular Material is the required component library for all interactive UI primitives (buttons, inputs, dialogs, tables, navigation, form controls, menus, chips, badges, etc.). Custom component implementations that duplicate Material functionality are forbidden.

Tailwind CSS is the primary layout and styling mechanism. All visual composition, spacing, typography, and responsive behavior must use Tailwind utility classes in templates.

Custom CSS custom properties or SCSS variables are permitted only when:
- Overriding Material component internals that Tailwind cannot reach
- Defining design tokens (colors, spacing, radii, typography) in the theme configuration
- Implementing complex responsive behavior that utility classes cannot express cleanly

```html
<!-- Correct: Material component styled with Tailwind -->
<button mat-button
        class="inline-flex items-center justify-center rounded-md px-4 text-sm font-semibold">
  Action
</button>

<!-- Wrong: custom button instead of Material -->
<button class="my-custom-btn">Action</button>

<!-- Wrong: Material with proprietary theming instead of Tailwind -->
<button mat-raised-button color="primary">Action</button>
```

### T1.12 — Relative Units Only (No `px` for Layout)

Pixel values (`px`) must not be used for layout, spacing, typography, or sizing. All visual measurements must use relative units that respect user preferences and browser zoom.

| Use case | Required unit | Rationale |
|---|---|---|
| Spacing, padding, margin | `rem` (Tailwind spacing scale) | Scales with root font-size |
| Font sizes | `rem` | Respects user browser font preferences |
| Component-relative sizing | `em` | Inherits from parent context |
| Layout widths, responsive | `%`, `vw`, `vh`, `fr` | Fluid by nature |
| Border widths, 1px hairlines | `px` (only exception) | Must not scale with zoom |

```scss
// Correct: relative units
.component { padding: 1rem; font-size: 0.875rem; gap: 0.5em; }

// Wrong: pixel values for layout
.component { padding: 16px; font-size: 14px; gap: 8px; }
```

In Tailwind v4, the spacing scale (`p-4`, `m-2`, `text-lg`) already maps to `rem`. Arbitrary values (`p-[16px]`) are forbidden for layout purposes.

---

## Tier 2 — Current Standards

These patterns are consistently used across the codebase. Deviations require a justification comment in the PR.

### T2.1 — Feature Page Structure

Feature page components live in `features/<feature>/pages/<feature>-page/`. Feature-level services and utilities live in `features/<feature>/services/` or `features/<feature>/utils/`.

```
features/
  example-feature/
    example-feature.routes.ts
    pages/
      example-feature-page/
        example-feature-page.ts
        example-feature-page.html
        example-feature-page.scss
    services/
      example-feature.service.ts
```

Feature page class names follow the `PascalCase` + `Page` suffix pattern.

### T2.2 — Feature Route File Pattern

Each feature has a `<feature>.routes.ts` file in its root directory, exporting a single `UPPER_SNAKE_CASE` constant of type `Routes`.

```typescript
import { Routes } from '@angular/router';

export const EXAMPLE_FEATURE_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/example-feature-page/example-feature-page').then((m) => m.ExampleFeaturePage),
  },
];
```

### T2.3 — Shared UI Component Structure

Reusable presentational components live in `shared/ui/<component-name>/` or the project's equivalent shared directory. Shared components must be self-contained — no feature-specific imports.

```
shared/
  ui/
    example-widget/
      example-widget.ts
      example-widget.html
      example-widget.scss
```

### T2.4 — Core Singleton Services

Application-wide singleton services live in `core/services/` (or the project's equivalent) and use `providedIn: 'root'`. Feature-scoped services live inside their feature folder. Component-scoped logic is provided in the component's `providers` array.

```typescript
@Injectable({ providedIn: 'root' })
export class AppConfigService { }
```

| Scope | Location | Provider |
|---|---|---|
| App-wide | `core/services/` | `providedIn: 'root'` |
| Feature-scoped | `features/<feature>/services/` | `providedIn: 'root'` or feature route |
| Component-scoped | Colocated with component | Component's `providers` array |

### T2.5 — Lazy Loading for All Routes

All feature routes must use lazy loading (`loadComponent` for single pages, `loadChildren` for feature route groups). No eager imports in route definitions.

### T2.6 — Kebab-Case File Names

All file names use kebab-case. No camelCase or PascalCase in file names.

```
Correct:   example-page.ts, shared-component.ts, my-service.ts
Wrong:     ExamplePage.ts, SharedComponent.ts, MyService.ts
```

### T2.7 — PascalCase Class Names

Component, service, directive, and pipe class names use PascalCase. Selector names use kebab-case. Type and interface names use PascalCase.

| Artifact | Convention | Example |
|---|---|---|
| Component class | PascalCase | `ExamplePage`, `SharedWidget` |
| Service class | PascalCase + `Service` | `AuthService`, `ConfigService` |
| Directive class | PascalCase + `Directive` | `TooltipDirective` |
| Pipe class | PascalCase + `Pipe` | `CurrencyPipe` |
| Selector | Project prefix + kebab-case | `app-example-page` |
| Route constant | `UPPER_SNAKE_CASE` + `_ROUTES` | `ADMIN_ROUTES` |

### T2.8 — CSS Framework as Primary Styling System

Utility classes (Tailwind or equivalent) are the primary styling mechanism. All layout and visual styling must use utility classes in templates. Custom CSS/Sass in `.scss` files is reserved for:

- Component-specific layout that utility classes cannot express cleanly (e.g., CSS Grid scaffolding)
- Focus/hover/active states that require CSS-specific combinators
- Media query overrides for complex responsive behavior
- Third-party component library token/theming overrides

### T2.9 — Component Library Styled via Utilities

If using a component library (Angular Material, PrimeNG, etc.), its components must be styled using utility classes or CSS custom property overrides. Do not use the library's proprietary theming API directly on individual components — prefer a global theme bridge via CSS custom properties.

```html
<!-- Correct: utility classes + component library -->
<a mat-button
   class="inline-flex items-center justify-center rounded-md px-4 text-sm font-semibold">
  Action
</a>

<!-- Wrong: library-only theming -->
<a mat-raised-button color="primary">Action</a>
```

### T2.10 — Empty SCSS Files Allowed

Component `.scss` files may be empty. They exist as placeholders for future component-specific styles. Do not delete them.

### T2.11 — `readonly` for Injected Services and Inputs

All `inject()` calls and `input()`/`input.required()` signals must be declared as `readonly` class fields.

```typescript
// Correct
private readonly auth = inject(AuthService);
readonly title = input.required<string>();

// Wrong
auth = inject(AuthService);
title = input.required<string>();
```

---

## Tier 3 — Future Conventions

These are not enforced today but represent the target architectural direction. Stories should move these items from Tier 3 to Tier 2 or Tier 1.

### T3.1 — Component Tests

Every component and service must have a co-located `*.spec.ts` file. Use the project's configured test framework (Vitest, Jest, or Jasmine with Karma).

**Target pattern:**
```typescript
import { TestBed } from '@angular/core/testing';
import { MyFeaturePage } from './my-feature-page';

describe('MyFeaturePage', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MyFeaturePage],
    }).compileComponents();
  });

  it('should create', () => {
    const fixture = TestBed.createComponent(MyFeaturePage);
    expect(fixture.componentInstance).toBeTruthy();
  });
});
```

### T3.2 — Mock Data Annotations

All mock or hardcoded data in the codebase must be annotated with:

- `// TODO: mock — replace with real data` for inline data values
- `// TODO: mock — replace with real API` for mock services or methods
- `// TODO: mock — replace with real component` for placeholder UI elements
- `// TODO: mock — replace with dynamic config` for hardcoded configuration

### T3.3 — HttpClient with Interceptor

Configure `provideHttpClient(withInterceptors([...]))` in the application config when API integration begins. All HTTP calls must go through a typed service layer, never directly from components.

### T3.4 — Error Handling Strategy

Implement a structured global error handler via `ErrorHandler` provider. Replace bare `console.error` in bootstrap with proper error reporting. Implement per-feature error boundaries and user-facing error states.

### T3.5 — State Management

Adopt a signal-based state management solution (Angular SignalStore or plain Angular signals + services). Prefer signals over RxJS-based stores for new state management.

### T3.6 — Structured Logging

Implement a logging service with log levels, correlation IDs, and structured output. All `console.*` calls outside of the logging service are forbidden once the service is in place.

### T3.7 — Environment Configuration

Use Angular's environment files or injection tokens for environment-specific configuration. No hardcoded environment values in source files (API URLs, feature flags, app metadata).

### T3.8 — i18n / Localization

Prepare components for i18n using Angular's localization framework or an approved translation library. Use `$localize` tagged templates or equivalent. No hardcoded user-facing strings in templates.

### T3.9 — Design Tokens as the Sole Source of Visual Values

All colors, spacing values, radii, and typography must be defined as design tokens (CSS custom properties or equivalent). Hex color values and magic numbers are only allowed in the token definition file, never in component templates or styles.

---

## Styling Hierarchy

When the project uses a CSS utility framework alongside a component library:

```
Primary:     Utility classes in HTML templates
Secondary:   Component library components (styled via utility classes / CSS custom properties)
Fallback:    CSS custom properties (design tokens)
```

---

## No Hardcoded Visual Values

Hex color values, font sizes, spacing values, and other visual constants are only allowed in:

1. The design token / theme configuration file
2. Global stylesheets within CSS custom property declarations
3. Component library theming configuration

Never use hardcoded visual values in:
- Component `.scss` files (use tokens or utility classes instead)
- Inline `style` attributes in HTML
- TypeScript string literals

---

## Mock Data Annotation Rules

All mock or hardcoded data must be annotated. This starts as a Tier 3 rule with an immediate path to Tier 1 once the first real API integration is complete.

### Required annotations

| Content type | Annotation |
|---|---|
| Hardcoded data values | `// TODO: mock — replace with real data` |
| Mock services or methods | `// TODO: mock — replace with real API` |
| Placeholder UI elements | `// TODO: mock — replace with real component` |
| Navigation/routing mocks | `// TODO: mock — replace with dynamic config` |

### Example

```typescript
// TODO: mock — replace with real data
readonly appName = 'MyApplication';
readonly tagline = 'A sample application';

// TODO: mock — replace with dynamic config
readonly navigationItems: readonly NavItem[] = [
  { label: 'Home', route: '/', icon: 'home' },
];
```

---

## Test Conventions (Target State)

### Framework
Use the project's configured test framework. The pattern below uses TestBed from `@angular/core/testing`.

### Location
- `*.spec.ts` co-located with the source file
- Excluded from application build via `tsconfig.app.json`

### Pattern

```typescript
import { TestBed } from '@angular/core/testing';
import { MyComponent } from './my-component';

describe('MyComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MyComponent],
    }).compileComponents();
  });

  it('should create the component', () => {
    const fixture = TestBed.createComponent(MyComponent);
    const component = fixture.componentInstance;
    expect(component).toBeTruthy();
  });
});
```

### Naming Convention

```
describe('<ClassName>', () => {
  it('should <expected behavior>', () => {
    // ...
  });
});
```

---

## Version-Aware Angular Rule

Always use the latest stable Angular APIs available in the project's version.

Before introducing any older pattern (decorator-based inputs, NgModules, `constructor` injection, etc.), check:
1. Is there a signals-based equivalent?
2. Is there a standalone equivalent?
3. Is there a functional equivalent?

If the answer to any of these is "yes", use the modern API. Older patterns are only acceptable when the project's Angular version does not yet provide a modern alternative for that specific use case.

---

## Rule Index

| ID | Rule | Tier |
|---|---|---|
| T1.1 | Standalone components only | Enforced |
| T1.2 | OnPush change detection | Enforced |
| T1.3 | `inject()` for DI | Enforced |
| T1.4 | Signals-first API | Enforced |
| T1.5 | Separate template/style files | Enforced |
| T1.6 | Path aliases (no deep relative imports) | Enforced |
| T1.7 | Consistent selector prefix | Enforced |
| T1.8 | TypeScript strict mode | Enforced |
| T1.9 | EditorConfig formatting | Enforced |
| T1.10 | `UPPER_SNAKE_CASE` route constants | Enforced |
| T1.11 | Angular Material mandatory + Tailwind-first layout | Enforced |
| T1.12 | Relative units only (no `px` for layout) | Enforced |
| T2.1 | Feature page structure | Standard |
| T2.2 | Feature route file pattern | Standard |
| T2.3 | Shared UI component structure | Standard |
| T2.4 | Core singleton services (with scope rules) | Standard |
| T2.5 | Lazy loading for all routes | Standard |
| T2.6 | Kebab-case file names | Standard |
| T2.7 | PascalCase class names | Standard |
| T2.8 | CSS framework as primary styling | Standard |
| T2.9 | Component library styled via utilities | Standard |
| T2.10 | Empty SCSS files allowed | Standard |
| T2.11 | `readonly` for injected services and inputs | Standard |
| T3.1 | Component tests | Future |
| T3.2 | Mock data annotations | Future |
| T3.3 | HttpClient with interceptor | Future |
| T3.4 | Error handling strategy | Future |
| T3.5 | State management (signals-based) | Future |
| T3.6 | Structured logging | Future |
| T3.7 | Environment configuration | Future |
| T3.8 | i18n / localization | Future |
| T3.9 | Design tokens as sole visual value source | Future |
