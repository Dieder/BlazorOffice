---
name: agent-framework-agui-webchat
description: Build and adapt AG-UI chat endpoints and Blazor clients in BlazorOffice using the Microsoft Agent Framework sample as a reference.
auto_invoke: true
triggers:
  - AG-UI
  - AGUI
  - Agent Framework web chat
  - AGUIChatClient
  - MapAGUIServer
---

# Agent Framework AG-UI Web Chat

Use this guide when changing the AG-UI chat path in this repository. The upstream sample is a reference implementation, not a drop-in project: it is a separate .NET 10 server and Blazor Server client, while BlazorOffice is a .NET 11 web host with a Blazor WebAssembly client. Check the linked sources and current package versions before adapting APIs.

## Verified sources

This guide is based on the upstream sample at commit [`2ac9b2c`](https://github.com/microsoft/agent-framework/tree/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat):

- [Sample README](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat/README.md) — prerequisites, split-process startup, configuration, and sample UI.
- [Server `Program.cs`](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat/Server/Program.cs) and [server project](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat/Server/AGUIWebChatServer.csproj) — agent creation and endpoint hosting.
- [Client `Program.cs`](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat/Client/Program.cs), [client project](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat/Client/AGUIWebChatClient.csproj), and [chat page](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIWebChat/Client/Components/Pages/Chat/Chat.razor) — client registration and streamed UI flow.
- [AG-UI samples README](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/02-agents/AGUI/README.md) — protocol outline and security guidance.
- [ASP.NET Core Blazor AI components (.NET 11)](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/ai-components?view=aspnetcore-11.0) — `IChatClient` integration, UI blocks, and AG-UI-specific features.

Repository references: [`BlazorOffice/Program.cs`](../../../BlazorOffice/Program.cs), [`BlazorOffice/Chat/ChatApi.cs`](../../../BlazorOffice/Chat/ChatApi.cs), [`BlazorOffice.Client/Program.cs`](../../../BlazorOffice.Client/Program.cs), [`BlazorOffice.Client/Components/AgentChat.razor`](../../../BlazorOffice.Client/Components/AgentChat.razor), [`BlazorOffice/BlazorOffice.csproj`](../../../BlazorOffice/BlazorOffice.csproj), [`BlazorOffice.Client/BlazorOffice.Client.csproj`](../../../BlazorOffice.Client/BlazorOffice.Client.csproj), and [`BlazorOffice.Tests/ChatFeatureTests.cs`](../../../BlazorOffice.Tests/ChatFeatureTests.cs).

## Protocol and request flow

AG-UI carries a run over HTTP: the client posts JSON input containing the conversation messages, and the server streams JSON-serialized AG-UI events back using Server-Sent Events (SSE). `MapAGUIServer` connects the HTTP endpoint to an Agent Framework agent; `AGUIChatClient` consumes that endpoint as an `IChatClient` and turns the stream into response updates. The upstream sample documents that its client sends the conversation history on each turn; it does not depend on an `IChatClient` conversation ID to restore server state. Do not invent a separate chat JSON envelope for this route.

**Upstream sample:** `Server/Program.cs` registers AG-UI hosting, creates a `ChatClientAgent`, and maps `/ag-ui`. Its Blazor Server client registers a named `HttpClient` using `AGUI_SERVER_URL` (defaulting to `http://localhost:5100`), then wraps it in `AGUIChatClient`. The chat page streams updates from the injected `IChatClient`, accumulates text, and cancels an active response when starting another turn or resetting the conversation.

**BlazorOffice:** the web host registers `AddAGUIServer()` and maps `/ag-ui` to the lazily created agent from `FoundryAgentChatService`. The WebAssembly client registers `AGUIChatClient` over an `HttpClient` whose base address is the app origin, with the relative endpoint segment `ag-ui`. `AgentChat.razor` injects `IChatClient` and hands it to the UI agent. Therefore the current client and endpoint are same-origin; do not copy the sample's second client process, `AGUI_SERVER_URL`, or its ports unless deliberately moving the endpoint to another origin.

The host also maps `/api/chat`, a separate request/response JSON endpoint handled by `ChatApi`. That route is not the AG-UI streaming contract; keep its tests and DTO changes distinct from AG-UI event-stream changes.

## Blazor AI components and AG-UI are separate layers

The official [.NET 11 Blazor AI components guide](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/ai-components?view=aspnetcore-11.0) describes two complementary but distinct layers:

- `Microsoft.AspNetCore.Components.AI` is the Blazor UI layer. Its `UIAgent` maps streaming `IChatClient` updates into UI-oriented content blocks. `ChatPage` supplies a chat shell (conversation boundary, message list, and input); use `BlockRenderer<TBlock>` when the app needs custom rendering.
- `AGUI.Client` is a transport adapter: `AGUIChatClient` implements `IChatClient` over the AG-UI endpoint, translating its event stream into chat response updates. The AG-UI HTTP request/event stream is the remote protocol contract; it is not the Blazor component or content-block model.

Basic `ChatPage`/`UIAgent` conversation rendering can use any `IChatClient`. AG-UI is specifically needed when a remote agent and Blazor client must exchange AG-UI capabilities such as frontend tool declarations/actions, backend tool events, approval interrupts, shared-state events, or AG-UI conversation identifiers. The components map ordinary chat updates for rendering; for richer AG-UI behavior, use `ChatResponseUpdate.RawRepresentation` and explicit state/block handlers where appropriate. Don't assume that adding the UI package alone implements AG-UI transport, or that registering `AGUIChatClient` automatically supplies custom tool or state UI.

In this repository, `BlazorOffice.Client.csproj` already references both `Microsoft.AspNetCore.Components.AI` and `AGUI.Client`. `BlazorOffice.Client/Program.cs` registers the AG-UI client as `IChatClient`; `AgentChat.razor` constructs and disposes a `UIAgent`, renders it with `ChatPage`, and customizes `RichContentBlock` output with `BlockRenderer`. This aligns with the documented layering. The official guide marks `Microsoft.AspNetCore.Components.AI` experimental and prerelease throughout .NET 11, so verify package/API compatibility before upgrading or adopting newer component features.

## Agent, configuration, and run commands

**Upstream configuration is sample-specific.** Its server reads `AZURE_OPENAI_ENDPOINT` and `AZURE_OPENAI_DEPLOYMENT_NAME`, uses `DefaultAzureCredential`, and targets an Azure OpenAI deployment. Its README starts the server and client separately on ports 5100 and 5000.

**BlazorOffice configuration is repository-specific.** `FoundryAgentChatService` reads `Foundry:ApiUrl` and `Foundry:Model`, plus optional `Foundry:ApiKey`. Environment-variable equivalents are `Foundry__ApiUrl`, `Foundry__Model`, and `Foundry__ApiKey`. It requires an absolute HTTP(S) URL and a model name. With an API key it creates a key-authenticated Azure OpenAI client; otherwise it uses `DefaultAzureCredential` in Development and system-assigned `ManagedIdentityCredential` outside Development. The service loads `instructions.md` and the published `skills` directory before creating its `ChatClientAgent`. Do not copy upstream environment-variable names into this app or commit credentials to `appsettings.json`.

In PowerShell, configure the endpoint and model for the current process, then run the single web host:

```powershell
$env:Foundry__ApiUrl = "https://<resource>.openai.azure.com"
$env:Foundry__Model = "<deployment-or-model-name>"
# Optional when using key authentication; otherwise sign in for DefaultAzureCredential.
$env:Foundry__ApiKey = "<secret>"
dotnet run --project BlazorOffice\BlazorOffice.csproj
```

The checked-in Development launch profile uses `http://localhost:5274` (and HTTPS at `https://localhost:7100`). Open the app there; its AG-UI endpoint is `/ag-ui`. Build the solution with `dotnet build BlazorOffice.slnx` and run the test project with `dotnet test BlazorOffice.Tests\BlazorOffice.Tests.csproj`.

## Authentication and session isolation

The model credential authenticates the server to Azure OpenAI; it does not authenticate a person to the web app or AG-UI endpoint. The upstream sample explicitly warns that its endpoint is unauthenticated. The current repository's `Program.cs` registers and maps the AG-UI endpoint but does not show authentication middleware or endpoint authorization. Before exposing it to untrusted callers, configure the application's real authentication scheme, authorization services and middleware, and require authorization on `/ag-ui`.

If adding persisted agent sessions in a multi-user host, also configure an `IsolationKeyProvider` based on a trusted, stable caller identity. A thread ID is conversation context, not proof of ownership; authorization and caller-scoped session isolation solve different problems. A browser login also does not automatically attach that user's credential to a separately hosted AG-UI server: the outbound `HttpClient` must forward/acquire an appropriate credential on every request. See the upstream [security considerations](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/02-agents/AGUI/README.md#security-considerations) before adding persistence or a cross-origin service.

## Errors and tests

BlazorOffice's middleware scopes AG-UI exception handling to `/ag-ui` and only writes an error response before the response has started. It logs configuration failures and returns HTTP 503 with a `ChatError`; other pre-stream failures are logged and returned as a generic HTTP 502 `ChatError`. Once streaming has begun, the server cannot replace the response with a new JSON error body. Keep client-visible messages free of provider or credential details.

The existing `ChatFeatureTests` cover the separate `/api/chat` handler's validation, response and error mapping, plus agent configuration/credential behavior and a logging-agent wrapper. They do not prove the AG-UI endpoint's SSE wire behavior. For changes to streaming, add focused tests at the appropriate level for endpoint mapping, request/event streaming, cancellation, and authorization; avoid treating `ChatApi` unit tests as AG-UI protocol tests. Run the existing suite with:

```powershell
dotnet test BlazorOffice.Tests\BlazorOffice.Tests.csproj
```

## Adaptation and troubleshooting

- Keep the endpoint route and the `AGUIChatClient` endpoint segment aligned (`/ag-ui` on the host, `ag-ui` relative to the client's base address).
- For a 503, check the repository's `Foundry:ApiUrl` and `Foundry:Model` settings, the published `instructions.md`, and whether the expected development credential or production managed identity is available.
- For a 502, inspect server logs for the underlying provider failure, then verify the endpoint, model, and credential permissions. The response is intentionally generic.
- If the app loads but chat cannot connect, confirm the web host is running and that the browser's same-origin `/ag-ui` request reaches the mapped route. When splitting client and server, configure the outbound base URL and authentication deliberately; do not assume the sample's defaults apply.
- If a new conversation or turn is cancelled during streaming, preserve cancellation semantics rather than converting caller cancellation into a provider error. The existing JSON handler explicitly rethrows cancellation; test the AG-UI streaming path separately when changing it.
- If changing UI behavior, use `AgentChat.razor` and the current `ChatPage`/`UIAgent` integration as the repository baseline. The upstream sample's component tree and Blazor Server lifecycle are not the same implementation.
