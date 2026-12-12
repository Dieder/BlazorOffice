---
applyTo: "src/*.Api/**/*.cs"
---


# REST API guidelines

## Existing conventions
- Follow the repository's established API conventions.
- Preserve existing client contracts unless a breaking change is approved.
- Do not redesign unrelated endpoints for stylistic consistency.

## Resource naming
- Use resource-oriented URLs, typically with plural nouns:
  /customers
  /customers/{customerId}
  /customers/{customerId}/orders
- Use consistent casing and naming across routes.
- Avoid implementation details such as table names in public contracts.
- Use action endpoints when an operation cannot be modeled clearly as
  a resource operation; do not force every business action into CRUD.
- Avoid deep nesting unless required by resource ownership or semantics.

## HTTP methods
- GET retrieves resources and must not request state-changing behavior.
- POST creates resources or performs operations that are not naturally
  represented by another method.
- PUT creates or replaces the state of a resource at a known URI.
- PATCH performs partial updates using a clearly documented format.
- DELETE removes a resource.
- Preserve the safe and idempotent semantics of HTTP methods.
- Idempotency concerns the intended server-side effect, not identical
  response codes across repeated requests.

## Status codes
- Use 200 for successful responses with a body.
- Use 201 when creating a resource; provide a Location header identifying
  the resource when applicable.
- Use 202 when processing is accepted but not complete; document how
  clients can monitor progress.
- Use 204 for successful responses without a body.
- Use 400 for malformed requests or validation failures according to
  the existing API convention.
- Use 401 when valid authentication credentials are missing.
- Use 403 when access is refused despite recognized credentials.
- Use 404 when a resource is absent, or when intentionally concealing
  its existence under the authorization policy.
- Use 409 for conflicts with the current resource state.
- Use 412 when a conditional request precondition fails.
- Use 429 for rate limits; provide retry guidance when available.
- Do not return 200 with an error object for failed requests.

## Request and response contracts
- Use explicit API DTOs rather than exposing persistence entities directly.
- Allow only intended writable fields to prevent over-posting.
- Keep JSON naming and serialization conventions consistent.
- Document required, optional, nullable, and defaulted fields.
- Use unambiguous timestamps with an offset or UTC designation.
- Define units and precision for monetary and measurement values.
- Avoid returning sensitive or internal-only fields.

## Validation and errors
- Validate request shape and enforce business rules at appropriate layers.
- Use consistent ProblemDetails responses where supported.
- Include useful field-level validation errors.
- Do not expose stack traces, SQL details, secrets, or internal paths.
- Provide a correlation identifier when supported by the application.

## Collections
- Bound collection sizes and validate pagination parameters.
- Follow the existing pagination convention.
- Use deterministic ordering with a tie-breaker.
- Consider cursor pagination for large or frequently changing collections.
- Allow only supported filtering and sorting fields.
- Do not promise total counts unless their cost is acceptable.

## Security
- Enforce authorization for every protected operation.
- Verify resource ownership and tenant isolation.
- Never trust a resource identifier merely because it came from a client.
- Apply appropriate request-size and resource-usage limits.
- Do not place secrets or access tokens in URLs.

## Concurrency and retries
- Protect updates against lost changes where required.
- Use ETags and If-Match when appropriate for the API design.
- Consider idempotency keys for retryable creation or payment operations.
- Define key scope, request matching, expiry, and replay behavior when
  implementing idempotency keys.
- Do not blindly retry operations with non-idempotent effects.

## Compatibility and documentation
- Follow the existing API versioning policy; do not add versioning
  infrastructure without a requirement.
- Treat removals, renamed fields, changed types, and stricter validation
  as potential breaking changes.
- Keep OpenAPI schemas, response codes, and security requirements accurate.
- Document relevant examples and error responses.
- Add integration tests covering HTTP contracts and authorization.
