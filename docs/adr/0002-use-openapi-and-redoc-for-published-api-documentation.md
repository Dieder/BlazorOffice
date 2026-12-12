# ADR-0002: Use OpenAPI and Redoc for published API documentation

- Status: Accepted
- Date: 2026-12-12

## Context

The repository contains one or more HTTP APIs that require documentation
for internal or external consumers.

The team wants documentation that is:
- derived from the implemented API contract
- easy to publish automatically
- readable as a static documentation site
- low-overhead to host
- suitable for version-controlled delivery

The team also wants to avoid maintaining large amounts of hand-written
API reference content that can drift from the implementation.

Swagger UI and Redoc both support rendering OpenAPI documents, but they
serve different primary use cases.

## Decision

The team will:
- generate OpenAPI documents from the API during CI
- publish API reference documentation using Redoc
- host the generated documentation as a static site on GitHub Pages

The repository will store a static `docs/index.html` that renders the
generated `openapi.json` through Redoc.

Swagger UI may still be used in local development environments for API
exploration and interactive testing, but Redoc will be the default
published documentation viewer.

## Alternatives considered

### Swagger UI as the published documentation site
Pros:
- interactive API exploration
- familiar to many developers
- useful for manual testing

Cons:
- less polished as a static reference experience
- interactive usage depends on API reachability and CORS behavior
- encourages mixing documentation and runtime testing concerns

### Hand-written Markdown API reference
Pros:
- flexible presentation
- easy to edit directly

Cons:
- high risk of documentation drift
- duplicates information already present in API contracts
- costly to maintain as APIs evolve

### No published static documentation
Pros:
- least setup effort

Cons:
- poor discoverability for consumers
- no stable documentation artifact
- greater reliance on local development environments

## Consequences

### Positive
- published documentation is generated from the API contract
- GitHub Pages hosting remains simple and low-overhead
- Redoc provides a clean reading experience for API consumers
- documentation can be regenerated automatically in CI
- local Swagger UI can still support developer testing scenarios

### Negative
- documentation quality depends on accurate OpenAPI metadata
- Redoc open-source rendering does not provide built-in interactive request execution like Swagger UI
- API startup and build must remain compatible with OpenAPI generation in CI
- generated documentation still requires discipline in summaries, descriptions, and schema annotations

## Notes

Implementation guidance:
- keep `docs/index.html` in source control
- generate `docs/openapi.json` during CI
- upload the `docs` directory as the GitHub Pages artifact
- pin frontend CDN versions where reproducibility matters
- ensure API descriptions, response codes, and schemas remain accurate
