---
applyTo: "**/*.cs,**/*.csproj,**/Directory.Build.props,**/Directory.Packages.props,**/global.json"
---

# C# / .NET 11 engineering instructions

## Source of truth
- Target net11.0 where specified by the project.
- Respect the SDK selected by global.json.
- Read .editorconfig, project files, and shared build configuration before editing.
- Follow the repository's existing architecture and conventions.
- Verify that proposed APIs exist in the installed SDK or referenced packages.
- Do not assume APIs are available merely because the target is .NET 11.
- Do not change target frameworks, SDK versions, or LangVersion unless requested.
- Do not enable preview features unless the repository explicitly opts into them.

## Change discipline
- Make the smallest coherent change that satisfies the request.
- Avoid unrelated refactoring, formatting, or dependency upgrades.
- Preserve public contracts unless a breaking change is explicitly approved.
- Prefer existing dependencies and framework facilities.
- Explain the need before introducing a package.
- Follow central package management when Directory.Packages.props is present.

## C# conventions
- Follow .editorconfig rather than introducing personal style preferences.
- Respect nullable reference types.
- Model optional

## SOLID design principles

Apply SOLID pragmatically. Prefer simple, maintainable designs over
unnecessary abstractions.

### Single Responsibility
- Keep each class or module focused on a cohesive responsibility.
- Separate HTTP handling from business rules and persistence concerns
  using the repository's existing architecture.
- Split components when they have distinct reasons to change.
- Do not create a new class for every small operation.

### Open/Closed
- Use extension points when there is a demonstrated need for variation.
- Prefer composition when extending behavior.
- Do not introduce speculative plugin systems or generic frameworks.
- Modifying existing code is acceptable when an abstraction would add
  more complexity than value.

### Liskov Substitution
- Implementations must honor their interface or base-type contracts.
- Do not strengthen preconditions or weaken promised behavior.
- Avoid implementations that throw NotSupportedException for ordinary
  operations defined by their contract.
- Prefer composition when inheritance cannot preserve expected behavior.

### Interface Segregation
- Keep interfaces focused on the needs of their consumers.
- Avoid large interfaces that force consumers to depend on unrelated methods.
- Do not create an interface for every class automatically.
- Introduce interfaces for meaningful boundaries, multiple implementations,
  or useful substitution in tests.

### Dependency Inversion
- Keep business policy independent of concrete infrastructure where practical.
- Use dependency injection at established application boundaries.
- Avoid constructing database clients or external service clients inside
  business logic.
- Do not introduce abstraction layers around stable framework types
  without a concrete benefit.

### Design review
- Explain new abstractions and the problem they solve.
- Prefer the simplest design that supports current requirements.
- Do not introduce repositories, factories, mediators, or additional layers
  solely to claim SOLID compliance.

