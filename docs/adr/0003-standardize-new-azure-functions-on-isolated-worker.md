# ADR-0003: Standardize new Azure Functions development on the isolated worker model

- Status: Accepted
- Date: 2026-12-12

## Context

The repository includes or is expected to include Azure Functions-based
workloads.

Azure Functions supports different programming models, which can lead to:
- inconsistent project structure
- inconsistent dependency injection and startup patterns
- confusion in engineering guidance
- higher maintenance cost across multiple Functions projects

The team wants a consistent direction for new Azure Functions development
that aligns with modern .NET engineering practices and repository-wide
guidance.

At the same time, existing Functions applications may already use older
patterns and cannot always be migrated immediately without cost or risk.

## Decision

New Azure Functions projects in this repository will use the
**isolated worker model**.

Existing Azure Functions applications using another model may remain in
place until there is a specific migration need, but new development
should not introduce mixed programming patterns without explicit approval.

Repository instructions for Azure Functions should assume the isolated
worker model unless a project explicitly documents otherwise.

## Alternatives considered

### Continue allowing multiple programming models with no standard
Pros:
- maximum flexibility for each project
- minimal immediate migration pressure

Cons:
- inconsistent architecture across repositories or solutions
- harder onboarding
- weaker shared guidance for AI agents and engineers
- more difficult maintenance over time

### Standardize on in-process model
Pros:
- may align with some existing older projects
- familiar for teams already using it

Cons:
- less aligned with the desired long-term engineering direction
- increases future inconsistency if newer projects choose isolated worker
- creates confusion when sharing examples and review guidance

### Standardize new work on isolated worker
Pros:
- clearer separation between trigger handling and business logic
- better alignment with modern .NET hosting and dependency injection patterns
- easier to define common repository guidance
- reduces ambiguity for implementation and review

Cons:
- older projects may temporarily differ from new ones
- migration of legacy apps still requires explicit planning
- package compatibility and runtime support must still be verified per project

## Consequences

### Positive
- new Functions projects follow a consistent engineering model
- repository instructions can be more concrete and useful
- onboarding becomes easier for contributors
- AI agents can apply clearer Azure Functions guidance
- testability and separation of concerns improve when business logic is kept outside trigger entry points

### Negative
- mixed models may still exist during transition periods
- migration work for older applications is deferred, not eliminated
- teams must verify runtime, package, and hosting compatibility for each Functions application
- some examples or templates from older projects may no longer be appropriate for new work

## Notes

Implementation guidance:
- keep trigger handlers thin
- place business logic in testable services
- verify runtime and package compatibility before framework upgrades
- document exceptions where a project does not follow the isolated worker standard
- include reliability guidance for retries, duplicate delivery, and partial failures in repository instructions
