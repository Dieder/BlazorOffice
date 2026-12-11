---
name: agent-framework-agui-client
description: Adapt the Microsoft Agent Framework AG-UI client patterns for streaming, continuation metadata, and client-side tools, especially in BlazorOffice.
auto_invoke: true
triggers:
  - AGUI client
  - AGUIChatClient client
  - AG-UI streaming client
  - RunStartedEvent
  - RunAgentInput continuation
---

# Agent Framework AG-UI Client

This skill focuses on the client implementation in Microsoft's `AGUIClient/Program.cs`: a .NET console app that calls a remote AG-UI endpoint. It is distinct from the separate Blazor web-chat and client/server guides. The console loop is a useful protocol example, but it is not the BlazorOffice UI architecture.

## Verified sources

The client source was checked at upstream commit [`2ac9b2c`](https://github.com/microsoft/agent-framework/tree/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer):

- [Client `Program.cs`](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/Program.cs) — setup, client tools, streaming, continuation, and errors.
- [Client project](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/AGUIClient.csproj) and [client README](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/README.md) — dependencies and run instructions.
- [Client serializer context](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/AGUIClientSerializerContext.cs), [sensor request](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/SensorRequest.cs), and [sensor response](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/SensorResponse.cs) — typed tool payload serialization.
- [Server `Program.cs`](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIServer/Program.cs) and [server smoke-test request](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIServer/AGUIServer.http) — the matching server route and example request.
- [Sample README](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/README.md) — broader server/client protocol and security context.

Repository references: [`BlazorOffice.Client/Program.cs`](../../../BlazorOffice.Client/Program.cs), [`BlazorOffice.Client/Components/AgentChat.razor`](../../../BlazorOffice.Client/Components/AgentChat.razor), [`BlazorOffice.Client/BlazorOffice.Client.csproj`](../../../BlazorOffice.Client/BlazorOffice.Client.csproj), [`BlazorOffice/Program.cs`](../../../BlazorOffice/Program.cs), and [`BlazorOffice.Tests/ChatFeatureTests.cs`](../../../BlazorOffice.Tests/ChatFeatureTests.cs).

## Connect to an AG-UI endpoint

The sample is a .NET 10 console project with `AGUI.Client`, `Microsoft.Agents.AI`, and `System.CommandLine`. It reads `AGUI_SERVER_URL` from environment variables or user secrets, defaulting to `http://localhost:5100`. It creates an `HttpClient` with a 60-second timeout and passes it, the server URL, and generated JSON serializer options to `AGUIChatClient`. The matching sample server maps its agent at `/`, so this base URL addresses that endpoint. If an AG-UI endpoint is mounted under a path, configure the client URL to include that path.

The client wraps `AGUIChatClient` as an `AIAgent` using `AsAIAgent`, creates one `AgentSession`, and starts its local message list with a system message. Keep the roles distinct: the AG-UI endpoint is the remote wire contract; the `AIAgent` and `AgentSession` are the client-side Agent Framework abstractions used by this console loop.

To run it, first start the matching AGUIServer as described in the [sample README](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/README.md). Then, from the sample root:

```powershell
$env:AGUI_SERVER_URL = "http://localhost:5100"
dotnet run --project AGUIClient\AGUIClient.csproj
```

The URL defaults to localhost, so setting the variable is only necessary when using a different server address. The sample reads that setting from environment variables or user secrets. Its HTTP client is disposed with the console run; use the application’s existing DI-managed client lifetime when adapting this pattern to a hosted Blazor app.

## Stream updates and handle content

`RunStreamingAsync` yields `AgentResponseUpdate` values as the server's event stream is parsed. The sample converts each update to `ChatResponseUpdate` to inspect `RawRepresentation`, and walks the update's `Contents`:

- `TextContent` is appended to the console as it arrives.
- `FunctionCallContent` and `FunctionResultContent` are displayed as tool activity, including any result exception.
- `ErrorContent` is displayed with its optional `Code` property (falling back to `Unknown`) and message.

The first update is used to print a run-start line when IDs are available. At the end, the sample uses the final collected update to display a run-ended line; it does not build a dedicated UI for every AG-UI event type. Adapt content handling to the client UI and avoid exposing raw exception details to users in a production interface.

## Thread and run continuation

`AGUIChatClient` is stateless and does not expose an `IChatClient.ConversationId`. The sample reads `ThreadId` and `RunId` from the raw `RunStartedEvent`; it also uses `ResponseId` as the run identifier in the streamed updates. For each later turn it supplies a `RunAgentInput` through `ChatOptions.RawRepresentationFactory`, carrying the existing `ThreadId` and setting `ParentRunId` to the previous run ID.

The console retains an `AgentSession` locally while separately retaining the remote thread and prior run IDs. Once continuation metadata is available, it clears the local message list after each completed turn and sends only the next user message. This is the sample's explicit continuation strategy, not a universal rule for all AG-UI clients. Preserve the thread/parent-run relationship when resuming this server conversation; start a fresh conversation when that relationship should be discarded. A thread ID is not a caller identity or authorization token.

## Client-side tools, approval, and state

The sample registers two client functions with `AIFunctionFactory.Create` before calling `AsAIAgent`: a console-background action and a typed sensor-reading function. These functions are supplied as the agent's client-side tools and execute in the console process when invoked. The typed sensor function passes `AGUIClientSerializerContext.Default.Options`; add request/result types to the serializer context when following this pattern with new types.

This client prints tool-call and result updates but does not ask a person to approve a call, and it does not map shared or predictive agent state. Do not equate displaying a function call with confirmation. If adding approval, define the approval workflow on the agent/server side and implement an explicit client decision flow; if adding state, map the relevant protocol events into application state. Neither behavior is implemented by this `Program.cs`.

## Cancellation and errors

The streaming loop passes its command cancellation token through `CreateSessionAsync` and `RunStreamingAsync`. `OperationCanceledException` is caught separately and logged as cancellation; other ordinary exceptions are logged as client failures, with fatal runtime exceptions excluded from that catch filter. Retain the caller's cancellation token when adapting the loop, and dispose the `HttpClient`/other owned resources.

The 60-second `HttpClient.Timeout` is a sample choice, not a protocol limit. Increase it or otherwise configure timeouts deliberately for long-running streams. The server may also send an `ErrorContent` update, which the sample handles inside the stream; transport/setup exceptions instead reach the outer exception handler.

The sample README warns that AG-UI callers are not authenticated. Azure credentials used by the server to call Azure OpenAI do not authenticate the console client to the AG-UI endpoint. Before using a remote endpoint outside trusted local development, configure endpoint authorization and send the required caller credential on each client request; follow the linked sample security guidance for session isolation.

## Adapting the client pattern to BlazorOffice

BlazorOffice already uses `AGUIChatClient`, but its client is a Blazor WebAssembly app: [`BlazorOffice.Client/Program.cs`](../../../BlazorOffice.Client/Program.cs) registers a scoped browser `HttpClient` based at the app origin, sets an infinite timeout for streaming, and registers `AGUIChatClient` as `IChatClient` with the relative segment `ag-ui`. The host maps that endpoint at `/ag-ui` in [`BlazorOffice/Program.cs`](../../../BlazorOffice/Program.cs). Do not copy the console app's `AGUI_SERVER_URL` or its separate-process run loop for this same-origin setup.

[`AgentChat.razor`](../../../BlazorOffice.Client/Components/AgentChat.razor) creates and disposes a `UIAgent` over the injected `IChatClient`, renders it through `ChatPage`, and handles a new chat by replacing that UI agent. Let the Blazor component model and existing chat UI consume streaming updates rather than writing to the console or duplicating the console's `AgentSession` loop. The app's `/api/chat` endpoint is a separate JSON request/response path, not the `AGUIChatClient` endpoint.

The current Blazor client does not configure the console sample's `AIAgent` client tools or its explicit `RawRepresentationFactory` continuation metadata. Add those only when the chosen UI/agent design requires them, and test that behavior specifically. The existing [`ChatFeatureTests`](../../../BlazorOffice.Tests/ChatFeatureTests.cs) focus on configuration and `/api/chat` behavior rather than proving the AG-UI event stream; run the repository suite with:

```powershell
dotnet test BlazorOffice.Tests\BlazorOffice.Tests.csproj
```
