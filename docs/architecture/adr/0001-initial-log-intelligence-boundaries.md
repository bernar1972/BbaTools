# ADR-0001: Initial Log Intelligence Boundaries and Project Count Exception

- **Date:** 2026-05-29
- **Status:** Accepted
- **Deciders:** berna, Copilot

## Context

The repository has approved scope for:

- a reusable .NET NuGet-first log intelligence runtime;
- first-class support for both `Microsoft.Extensions.Logging` and Serilog;
- OpenAI as the initial provider;
- a local Angular diagnostics viewer consuming a canonical export contract.

The project principles require a maximum of 3 projects for the initial implementation unless documented justification exists. The design must also avoid unnecessary abstractions and preserve reusable module boundaries.

## Considered Options

1. **Three .NET packages plus one Angular app**
   - `LogIntelligence.Core`
   - `LogIntelligence.Extensions.Logging`
   - `LogIntelligence.Serilog`
   - `apps/diagnostics-viewer`
   - OpenAI v1 implemented inside `LogIntelligence.Core`

2. **Four .NET packages plus one Angular app**
   - Separate `LogIntelligence.Provider.OpenAI`

3. **Three total projects by collapsing responsibilities**
   - Merge logger integrations and/or remove the viewer from the initial scope

## Decision

Adopt **Option 1**.

- Keep the **.NET runtime in exactly three production packages**:
  - `LogIntelligence.Core`
  - `LogIntelligence.Extensions.Logging`
  - `LogIntelligence.Serilog`
- Implement the **OpenAI v1 analyzer inside `LogIntelligence.Core`** behind an internal analyzer boundary rather than creating a separate provider package in v1.
- Allow **one additional Angular application** in the same repository as a **documented exception** to the 3-project simplicity rule, justified because it is a separate consumer deliverable on a different stack and should not force the .NET runtime into an over-collapsed design.
- Standardize on a single canonical contract family:
  - `DiagnosticEnvelope`
  - `DiagnosticInsight`
  - `CanonicalDiagnosticRecord`
  - `LogIntelligenceOptions` with nested policy objects

## Trade-offs (Pros / Cons)

### Pros

- Preserves first-class support for both logger ecosystems without introducing avoidable provider-package sprawl.
- Keeps the runtime package count minimal while still honoring library-first modularity.
- Decouples the Angular viewer from runtime internals through a stable exported contract.
- Avoids speculative provider abstraction packaging until a second provider or dependency pressure exists.

### Cons

- `LogIntelligence.Core` carries the OpenAI dependency in v1, increasing package weight and coupling.
- The repository still exceeds the simplicity rule numerically once the Angular app is included.
- Future provider extraction may require a package-boundary refactor.

## Implementation Plan (steps + rollback)

1. Define the canonical contracts and options in `LogIntelligence.Core`.
2. Implement export, sanitization, queueing, and OpenAI-backed analysis in core.
3. Implement `ILogger` and Serilog adapters in dedicated integration packages.
4. Scaffold the Angular viewer against the versioned canonical export contract.

Rollback:

- If Phase 3 reveals the OpenAI dependency is too heavy for core, split it into a dedicated provider package in a later approved phase.
- If the viewer causes excessive repository complexity, defer the Angular app while preserving the canonical export contract.

## References

- `docs/backlog/History1.1/README.md`
- `docs/backlog/History1.1/H1.1-EXECUTION-PLAN.md`
- `.sdd/memory/project-principles.md`
- `docs/governance/project-structure-rules.md`
