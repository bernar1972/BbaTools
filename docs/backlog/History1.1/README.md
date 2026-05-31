# History 1.1 - AI Log Intelligence NuGet and Local Diagnostics Viewer

## Metadata
- **Story Slug:** `history-1.1-ai-log-intelligence-viewer`
- **Status:** In Progress
- **Created:** 2026-05-28
- **Last Updated:** 2026-05-29
- **Owner:** berna
- **Module / Domain:** Developer diagnostics, structured logging, AI-assisted troubleshooting
- **Related Plan:** `./H1.1-EXECUTION-PLAN.md`
- **Documentation Review:** `./documentation-review.md`

## Description
As a .NET developer,

I want a reusable NuGet-based log intelligence capability plus a simple local Angular viewer,

So that I can understand failures faster from sanitized structured diagnostics and review them without coupling the solution to a hosted platform.

## User Scenarios & Testing

### User Story 1 - Capture enriched diagnostics from application logs (Priority: P1)

As a .NET developer,
I want the library to analyze selected log events asynchronously and emit structured diagnostics,
So that I can understand probable causes and suggested fixes without blocking the logging pipeline.

**Acceptance Scenarios:**
1. **Given** an application using `Microsoft.Extensions.Logging` or Serilog, **When** a configured error event is emitted, **Then** the library queues the event, sanitizes it, and produces a structured diagnostic result asynchronously.
2. **Given** the external AI analysis path is unavailable, **When** a matching event is processed, **Then** the application logging path remains fail-open and the original log flow continues without interruption.

---

### User Story 2 - Inspect exported diagnostics locally (Priority: P2)

As a developer or support engineer,
I want to open exported local diagnostic files in a simple Angular application,
So that I can review enriched diagnosis and the related sanitized source payload from my workstation.

**Acceptance Scenarios:**
1. **Given** one or more canonical diagnostic export files, **When** I load them in the Angular viewer, **Then** I can browse the enriched diagnosis, severity, timestamps, fingerprint, and suggested fix.
2. **Given** a selected diagnostic item, **When** I expand the context panel, **Then** I can review the associated sanitized original log payload.

---

### User Story 3 - Control analysis quality, privacy, and cost (Priority: P3)

As a platform owner,
I want to configure triggers, sanitization, provider options, and volume control,
So that the solution remains safe, predictable, and economically bounded.

**Acceptance Scenarios:**
1. **Given** configurable rules for event selection, **When** an event does not match the rules, **Then** it is not sent to the analysis pipeline.
2. **Given** deduplication, sampling, and rate-limiting are configured, **When** repeated failures occur, **Then** analysis volume is reduced according to policy.

---

### Edge Cases

- What happens when the same exception fingerprint appears repeatedly across a short time window and rate limiting suppresses repeated analysis?
- How does the system behave when sanitization strips key fields needed for diagnosis quality?
- Phase 1 decision: treat **NDJSON as the recommended baseline** for v1 simplicity; evaluate optional JSON array export during Phase 2 only if a concrete consumer need appears.

## Requirements

### Functional Requirements

- **FR-001**: The solution MUST provide a reusable NuGet-first architecture for AI-assisted log diagnostics.
- **FR-002**: The library MUST support first-class integration for both `Microsoft.Extensions.Logging` and Serilog with a shared core.
- **FR-003**: The library MUST analyze logs asynchronously through a bounded in-memory buffer and MUST NOT block the original logging path.
- **FR-004**: The library MUST sanitize outbound diagnostic payloads before any external provider call.
- **FR-005**: The library MUST emit structured diagnostic output through a dedicated diagnostic event and a consumer hook/callback.
- **FR-006**: The solution MUST support a canonical local export format consumable by an Angular viewer.
- **FR-007**: The Angular viewer MUST load local files client-side and display enriched diagnosis plus sanitized source log context.
- **FR-008**: The analysis pipeline MUST support configurable trigger rules, deduplication, sampling, and rate limiting.
- **FR-009**: The initial provider implementation MUST support OpenAI via a library-controlled base prompt with limited configuration extension.
- **FR-010**: Email alerting MUST remain outside the library scope and be handled by consumers or surrounding applications.

### Non-Functional Requirements

- **NFR-001**: The core package targets MUST support multi-target modern .NET, currently planned as `net8.0` and `net10.0`.
- **NFR-002**: The logging and diagnostic payload model MUST be structured, privacy-safe, and optimized for developer troubleshooting.
- **NFR-003**: The viewer MUST operate as a 100% client-side Angular application with no mandatory backend.
- **NFR-004**: The solution MUST remain fail-open when the analysis subsystem fails.
- **NFR-005**: The canonical export contract MUST remain stable across logger integrations.

### copilot-ai Guardrails Compliance

- [x] **Maintainability**: Feature boundaries will respect bounded contexts and layering
- [x] **Structured Logging**: All operations are designed around structured payloads and correlation-aware diagnostics
- [x] **Security**: Sanitization is mandatory before leaving process boundaries
- [x] **Testing**: Test-first implementation is mandatory per project principles

### Key Entities

- **Diagnostic Envelope**: Sanitized structured payload derived from a source log event and used as the input contract for AI analysis.
- **Diagnostic Insight**: Structured result containing problem summary, probable cause, suggested fix, severity, and fingerprint metadata.
- **Analysis Rule**: Consumer-defined rule set that determines which log events are eligible for analysis.
- **Canonical Export Record**: Stable file representation consumed by the local Angular diagnostics viewer.

## Success Criteria

### Measurable Outcomes

- **SC-001**: A developer can integrate the library with either `ILogger` or Serilog and receive structured diagnostic results for configured events.
- **SC-002**: Sanitized diagnostic exports can be loaded in the Angular viewer without a backend dependency.
- **SC-003**: The viewer makes the probable issue and suggested remediation clearer than the raw log alone for target failure scenarios.
- **SC-004**: The initial implementation preserves the original logging path under provider failure conditions.

## Assumptions & Clarifications

### Assumptions
- The same repository will host both the NuGet solution and the Angular viewer companion app.
- The canonical export contract is owned by the library ecosystem rather than by a specific logger integration.
- The v1 audience is developers and technical support users, not end users.
- Phase 1 finding: the repository currently contains governance and backlog artifacts only; no existing `.sln`, `.csproj`, `global.json`, Angular workspace, or package manifests were found at the repo root.
- Phase 1 deferral: select the .NET test framework during Phase 2 after the initial solution shape is approved.
- Phase 1 deferral: select the Angular version, workspace bootstrap, and frontend test stack during Phase 2 because no existing frontend workspace was detected.
- Phase 3.2 implementation note: the `.NET` solution now contains `LogIntelligence.Core`, `LogIntelligence.Extensions.Logging`, `LogIntelligence.Serilog`, and matching xUnit test projects; the Angular viewer remains intentionally deferred.

### Clarifications
Populated by Phase 1 and `sdd-clarify` when unresolved items are decided.

#### Session 2026-05-28
- Q: Should the product be NuGet-first or service-first?
- A: NuGet-first.
- Q: Should analysis run inline or delegated?
- A: Delegated asynchronously with a small bounded in-memory queue/buffer.
- Q: Should the Angular application read files locally or depend on a backend API first?
- A: Local files first, 100% client-side in v1.

#### Session 2026-05-28 - Phase 1 analysis
- Q: What existing implementation stack was detected in the repository?
- A: No existing .NET solution, project files, global.json, or Angular workspace were detected at the repository root; Phase 2 must define the initial scaffolding choices explicitly.
- Q: How should the unresolved export-shape ambiguity be handled for planning?
- A: Use NDJSON as the v1 baseline recommendation and defer optional JSON array support unless a concrete need emerges in Phase 2.

## Analysis
### Refinement - 2026-05-28
- The product scope now includes a companion Angular viewer in the same repository, but the viewer remains decoupled from runtime logging and reads local canonical exports only.
- Output is explicitly structured and developer-oriented: enriched diagnosis plus a suggested fix and access to the sanitized original payload.
- A design tension already exists between the desired modular package split and the project principle that limits initial implementation to 3 projects.

### Phase 1 analysis - 2026-05-28
- Observed fact: the repository currently acts as a governance and backlog shell; implementation code has not been scaffolded yet.
- Observed fact: Angular governance already exists in `docs/governance/project-structure-rules.md`, so the viewer should inherit those conventions instead of inventing new frontend rules.
- Decision: unresolved stack-specific choices are deferred to Phase 2 because there is no existing solution or workspace to inherit.

### Phase 2 design - 2026-05-29
- Decision: keep the .NET runtime in three production packages — `LogIntelligence.Core`, `LogIntelligence.Extensions.Logging`, and `LogIntelligence.Serilog`.
- Decision: keep OpenAI v1 inside `LogIntelligence.Core` behind an internal analyzer boundary; do not create a separate provider package in v1.
- Decision: allow one Angular app in the same repository as a justified exception to the 3-project simplicity rule, documented by ADR-0001.
- Decision: use Angular 20 standalone bootstrapped by Angular CLI, with `bootstrapApplication()`, Angular Material, Tailwind, strict TypeScript, and a single lazy-loaded diagnostics feature.
- Decision: use a single canonical contract family for callback and export: `DiagnosticEnvelope`, `DiagnosticInsight`, `CanonicalDiagnosticRecord`, and `LogIntelligenceOptions`.

### Phase 3.1 implementation - 2026-05-28
- Implemented the initial `.NET` solution with `LogIntelligence.Core` plus an xUnit test project for the approved core-only slice.
- Implemented canonical contracts, policy objects, a fail-open-oriented sanitizer, bounded queue primitives, NDJSON export writing, and an internal analyzer boundary for future OpenAI work.

### Phase 3.2 implementation - 2026-05-29
- Implemented a public asynchronous processing seam in `LogIntelligence.Core` with bounded queue ingestion, heuristic default insight generation, canonical callback sinks, and explicit fault capture for fail-open diagnostics.
- Implemented first-class `Microsoft.Extensions.Logging` and Serilog adapters that normalize severity, event identity, source context, correlation identifiers, and structured properties into the shared canonical envelope.
- Added xUnit coverage for both integrations, provider-failure fail-open behavior, and parity of emitted `CanonicalDiagnosticRecord` payloads across adapters.

## Acceptance Criteria
1. A story-approved design exists for a reusable .NET log intelligence library with a shared core and first-class integrations for `Microsoft.Extensions.Logging` and Serilog.
2. The story-approved design preserves fail-open logging behavior and mandates outbound sanitization.
3. The story-approved design defines a canonical local export contract for enriched diagnostic data.
4. An Angular viewer scope exists for local file loading, enriched diagnosis browsing, and sanitized original log inspection.
5. Phase 2 must either keep the initial implementation within the 3-project simplicity limit or document a justified exception.

## Technical Notes
- The library should prefer framework-native logging and configuration concepts over custom wrappers.
- OpenAI is the first concrete provider, but the design keeps a generic provider boundary.
- The Angular viewer should align with repository frontend rules: standalone components, `OnPush`, `inject()`, signals-first APIs, Angular Material, and Tailwind-first layout.
- Viewer implementation details now standardize on Angular 20, Angular CLI standalone bootstrap, and a single lazy-loaded diagnostics route with a signals-based feature store.
- The .NET test stack is standardized on xUnit for the new package test projects; the Angular viewer should use Angular TestBed-based component tests under the scaffolded Angular test tooling.

## Risks / Dependencies
- Project principle conflict: first-class modular packaging plus a viewer companion may exceed the 3-project initial implementation limit.
- Provider SDK selection inside `LogIntelligence.Core` remains a dependency risk, even though package boundaries are now decided.
- The Angular viewer depends on the canonical export contract remaining versioned and additive.
- Diagnosis quality depends on sanitization policy preserving enough context for useful troubleshooting.

## Scope Changes / Decisions
- Decision: Email alerting stays outside the library scope.
- Decision: Canonical local export is part of the product scope and is consumed by the local Angular viewer.
- Decision: The viewer will live in the same repository as the NuGet solution.
- Decision: ADR-0001 captures the package boundary and project-count exception rationale.

## Update History
- 2026-05-28 - Story created and enriched with Phase 0 SDD specification sections.
- 2026-05-28 - Phase 1 analysis completed: repo baseline documented, Angular governance linked, NDJSON baseline recommended, and stack/tooling choices explicitly deferred to Phase 2.
- 2026-05-29 - Phase 2 design completed: package boundaries fixed, Angular architecture selected, canonical contracts defined, and ADR-0001 added.
- 2026-05-28 - Phase 3.1 implemented: initial .NET solution scaffolded, core contracts and policy primitives added, xUnit tests authored, and validation tooling limitations recorded.
- 2026-05-29 - Phase 3.2 implemented: public processor seam added, `ILogger` and Serilog adapters shipped, and parity/fail-open adapter tests passed on `dotnet build` + `dotnet test`.
