---
applyTo: "src/*.Functions/**/*.cs,src/*.Functions/**/*.csproj,src/*.Functions/host.json,src/*.Functions/local.settings.json"
---

# Azure Functions engineering guidelines

## Runtime and project configuration
- Use the repository's existing Azure Functions worker model.
- For isolated-worker projects, use Microsoft.Azure.Functions.Worker
  APIs and compatible binding extensions.
- Use only isolated-worker programming models.
- Verify that the target framework is supported by the selected Azure
  Functions runtime, worker packages, hosting plan, and deployment tooling.
- Do not upgrade the target framework or worker packages unless requested.
- Follow existing host.json and application configuration conventions.

## Function design
- Keep function entry points focused on trigger handling and orchestration.
- Put business logic in independently testable services.
- Use dependency injection through the existing startup configuration.
- Do not create additional layers or interfaces without a concrete benefit.
- Avoid mutable static state and assumptions about instance lifetime.
- Assume instances may restart or scale out at any time.
- Do not rely on local files for durable application state.
- Use asynchronous APIs for I/O and propagate cancellation when supported.
- Avoid fire-and-forget work; await operations required for successful processing.

## Triggers and bindings
- Use the correct binding extension for the worker model.
- Keep trigger names, connection setting names, and binding configuration
  consistent with deployment configuration.
- Understand message settlement and retry behavior for each trigger.
- Do not assume every trigger provides exactly-once delivery.
- Document concurrency and ordering requirements.
- Do not change host-level concurrency settings without considering
  downstream capacity and other functions in the app.

## Reliability and idempotency
- Assume retried or duplicate invocations can occur.
- Make externally visible effects idempotent where required.
- Use stable event or business identifiers for deduplication.
- Make deduplication safe under concurrent execution.
- Do not assume deduplication and the business operation are atomic unless
  the implementation guarantees it.
- Distinguish transient failures from permanent invalid input.
- Use only retry mechanisms supported by the trigger and extension.
- Avoid stacking retries across SDK, function, and messaging layers
  without a bounded overall retry policy.
- Do not swallow exceptions and accidentally report success.
- Define poison-message or dead-letter handling where supported.
- Preserve enough diagnostic context to investigate failed processing
  without exposing sensitive payloads.

## Queue and Service Bus functions
- Respect lock duration, renewal, delivery count, and settlement behavior.
- Follow the configured automatic or manual settlement model.
- Do not complete a message before required processing succeeds.
- Handle invalid messages according to an explicit failure policy.
- Avoid logging complete message bodies by default.
- Preserve correlation identifiers when publishing follow-up messages.
- Test duplicate delivery and failures after partial processing.
- Use an outbox or equivalent pattern when atomic persistence and message
  publication are required and supported by the architecture.

## HTTP-triggered functions
- Follow applicable repository REST API instructions.
- Use the repository's selected HTTP model:
  HttpRequestData/HttpResponseData or ASP.NET Core integration.
- Do not mix HTTP models unintentionally.
- Validate inputs and return appropriate status codes.
- Treat function keys as shared access secrets, not user identity
  or sufficient resource-level authorization.
- Enforce authentication, authorization, ownership, and tenant isolation
  through the configured application and platform mechanisms.
- Do not expose sensitive endpoints anonymously.
- Keep request processing within relevant platform time limits.
- For long-running work, consider asynchronous processing and a status
  endpoint rather than keeping an HTTP request open.

## Timer-triggered functions
- Treat schedule changes as operational changes.
- Verify NCRONTAB expressions and applicable time-zone behavior.
- Do not assume schedules use the developer machine's local time zone.
- Make scheduled operations safe to rerun.
- Do not assume missed executions are automatically replayed.
- Review RunOnStartup carefully; avoid enabling it in production
  without an explicit operational requirement.

## Durable Functions
- Apply these rules only when Durable Functions is used.
- Keep orchestrator code deterministic and replay-safe.
- Do not perform direct network, database, or filesystem I/O in orchestrators.
- Use the orchestration context's supported time and GUID APIs instead
  of ordinary nondeterministic equivalents.
- Perform external I/O in activities or supported durable operations.
- Use durable timers rather than ordinary delays in orchestrators.
- Use replay-safe logging where supported.
- Assume activity side effects may need idempotency protection.
- Treat changes to running orchestration definitions as compatibility risks.
- Keep orchestration inputs, outputs, and history appropriately bounded.
- Do not place secrets or unnecessary sensitive data in persisted
  orchestration state.

## Configuration and secrets
- Never commit credentials in local.settings.json.
- Use approved local secret-management practices.
- Use managed identities and identity-based connections where supported.
- Apply least-privilege access to storage, messaging, and other services.
- Keep configuration names consistent across code and infrastructure.
- Do not assume local.settings.json is deployed to Azure.
- Validate required application configuration appropriately.

## Clients and resource usage
- Reuse thread-safe Azure SDK clients through dependency injection.
- Avoid creating a new HttpClient for every invocation.
- Use the existing HttpClient factory or client-management convention.
- Bound batch sizes, parallelism, payload sizes, and outbound requests.
- Consider downstream throttling and connection limits before increasing
  function concurrency.
- Honor cancellation and configure appropriate operation timeouts.

## Observability
- Use structured logging with useful event and business identifiers.
- Preserve distributed tracing context where supported.
- Do not log secrets, access tokens, or sensitive personal data.
- Avoid duplicate logging of the same failure at every layer.
- Follow the existing Application Insights or OpenTelemetry setup.
- Do not add high-cardinality metric dimensions without justification.

## Testing and verification
- Unit-test business logic separately from trigger adapters.
- Add integration tests for bindings and infrastructure behavior when feasible.
- Use Azurite only for the storage services and behavior it supports.
- Do not treat emulator tests as proof of production identity, networking,
  or all service behavior.
- Test duplicate events, cancellation, retries, and partial failures.
- Use Azure Functions Core Tools for local validation when available.
- Never run tests against production services without explicit approval.
- Report which build, test, and local-host checks ran.
- If required tools or services are unavailable, state that limitation.

## Deployment and operational changes
- Follow the existing deployment workflow and infrastructure-as-code.
- Do not change hosting plans, scaling settings, identities, or application
  settings without an explicit requirement.
- Check deployment compatibility with the app's hosting plan.
- Document new settings, permissions, bindings, and operational dependencies.
