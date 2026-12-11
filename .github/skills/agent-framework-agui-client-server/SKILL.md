---
name: agent-framework-agui-client-server
description: Build and adapt a remote AG-UI client/server pair in .NET using the Microsoft Agent Framework sample, while distinguishing it from BlazorOffice's implementation.
auto_invoke: true
triggers:
  - AG-UI client server
  - AGUIClientServer
  - remote AG-UI server
  - AGUIChatClient console
  - MapAGUIServer
---

# Agent Framework AG-UI Client and Server

Use this guide for the separate client/server pattern in Microsoft's `AGUIClientServer` sample. It is not the same application shape as BlazorOffice: the sample pairs an ASP.NET Core server with a console client, while this repository hosts a Blazor WebAssembly client and AG-UI endpoint in one web app.

## Verified sources

The upstream README was checked at commit [`2ac9b2c`](https://github.com/microsoft/agent-framework/tree/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer):

- [Sample README](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/README.md) — architecture, protocol, configuration, local run instructions, mixed tools, and caveats.
- [Server `Program.cs`](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIServer/Program.cs) and [server project](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIServer/AGUIServer.csproj) — AG-UI host, model client, agent tools, and session store.
- [Console client `Program.cs`](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/Program.cs) and [client project](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIClient/AGUIClient.csproj) — `AGUIChatClient`, client-side functions, streaming, and continuation metadata.
- [REST Client request](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/05-end-to-end/AGUIClientServer/AGUIServer/AGUIServer.http) — a manual endpoint smoke test.
- [Shared AG-UI security guidance](https://github.com/microsoft/agent-framework/blob/2ac9b2cd2f666607d745d490c2ba942cdc33ebaa/dotnet/samples/02-agents/AGUI/README.md#security-considerations) — authentication, authorization, and session isolation.

Repository references: [`BlazorOffice/Program.cs`](../../../BlazorOffice/Program.cs), [`BlazorOffice/Chat/ChatApi.cs`](../../../BlazorOffice/Chat/ChatApi.cs), [`BlazorOffice.Client/Program.cs`](../../../BlazorOffice.Client/Program.cs), [`BlazorOffice/BlazorOffice.csproj`](../../../BlazorOffice/BlazorOffice.csproj), [`BlazorOffice.Client/BlazorOffice.Client.csproj`](../../../BlazorOffice.Client/BlazorOffice.Client.csproj), and [`BlazorOffice.Tests/ChatFeatureTests.cs`](../../../BlazorOffice.Tests/ChatFeatureTests.cs).

## Sample architecture and endpoint

The sample has two independently run .NET 10 projects:

- **AGUIServer** is an ASP.NET Core host. It registers AG-UI services, builds an Azure OpenAI `IChatClient` using the Responses API with stored output disabled, registers a named `ChatClientAgent`, then maps that agent at `/` using `MapAGUIServer`. The agent includes a hosted web-search tool plus server-executed functions. The server configures JSON source-generation metadata for its request/tool types.
- **AGUIClient** is a console app. It creates an `AGUIChatClient` over an `HttpClient` pointed at the server URL, wraps it as an `AIAgent`, and adds client-side functions such as console actions and sensor reads. Its run loop streams updates and displays text, tool calls/results, run identifiers, and errors.

This is a remote-client protocol boundary, not a shared in-process object graph: the client sends HTTP requests and receives an event stream, while tools designated for the server run on the server and client tools run on the client.

### Mixed client and server tools

The sample enables `EnableInvocableFunctionBypassing` and configures a keyed in-memory session store. When a model turn requests both client and non-approval-required server functions, the server holds its deferred call in the session and initially sends the client call. The client executes its function and returns the result with the original call ID on a continuation for the same thread. The server then executes its retained function and returns the completed call/result history; the client must not execute that server function.

This behavior depends on both bypassing and server-side session retention. The sample's in-memory store is a local demonstration: it is lost on restart and has no capacity or eviction policy. Production persistence needs an appropriate durable store and caller isolation; do not make a client-replayed tool call the authority for server-side execution.

## AG-UI wire protocol and conversation continuation

AG-UI is HTTP POST with JSON input and a Server-Sent Events stream whose events are JSON-serialized. `MapAGUIServer` adapts the hosted agent to this endpoint. `AGUIChatClient` parses the stream into `AgentResponseUpdate` values. In the console client, the run ID is available as `ResponseId`; the thread ID is recovered from the raw `RUN_STARTED` event. The client then supplies the same thread ID and previous run ID as `ThreadId` and `ParentRunId` through `ChatOptions.RawRepresentationFactory` for the next run. This sample's loop sends only the next user message after continuation metadata is set; it does not rely on an `IChatClient.ConversationId`.

The `.http` request is a manual smoke-test example: it posts a thread ID, run ID, user message, and context to the server root and lets the REST Client display the SSE response. Treat the protocol as evolving and check the sample/API sources when upgrading; do not assume event details from this sample are immutable.

## Configuration, build, run, and smoke-test

The server reads `AZURE_OPENAI_ENDPOINT` and `AZURE_OPENAI_DEPLOYMENT_NAME`. For this sample, the endpoint value includes `/openai/v1/`; server authentication uses `DefaultAzureCredential` with the Azure AI scope. Authenticate locally (for example with `az login`) and ensure the identity has the required access to the Azure OpenAI resource. This sample calls the Azure OpenAI resource directly; its README says it does not require a Microsoft Foundry project. The server uses hosted web search through the Responses API, which can incur additional charges and has separate data-use terms.

The console client reads `AGUI_SERVER_URL` from environment variables or user secrets and defaults to `http://localhost:5100`. Its `HttpClient` timeout is 60 seconds in the sample; choose a timeout suitable for your own long-running streams.

From the sample directory, PowerShell commands equivalent to the README's startup steps are:

```powershell
$env:AZURE_OPENAI_ENDPOINT = "https://<resource>.openai.azure.com/openai/v1/"
$env:AZURE_OPENAI_DEPLOYMENT_NAME = "<deployment>"
dotnet build AGUIServer
dotnet run --project AGUIServer\AGUIServer.csproj --urls "http://localhost:5100"
```

In another terminal, run the console client:

```powershell
$env:AGUI_SERVER_URL = "http://localhost:5100"
dotnet run --project AGUIClient\AGUIClient.csproj
```

To check the endpoint before using the client, open `AGUIServer\AGUIServer.http` in Visual Studio or VS Code with a REST Client extension and send its request. The upstream README documents this smoke test and build/run steps, but does not document a separate automated test command for these two projects. A successful build or `.http` response is not a substitute for application-specific tests of streaming, tools, or authorization.

## Security and operational boundaries

The upstream sample is explicitly a local demo without caller authentication. `DefaultAzureCredential` authenticates the server to Azure OpenAI; it does not identify or authorize callers of the AG-UI endpoint. Before exposing the endpoint, configure a real ASP.NET Core authentication scheme and enforce endpoint authorization. If sessions persist, register caller-scoped isolation using a trusted identity claim. The sample permits missing isolation keys only for its single-user local in-memory setup; do not carry that allowance into a multi-user deployment. A thread ID is conversation metadata, not proof of ownership.

## How this differs from BlazorOffice

**BlazorOffice's current implementation is repository-specific:**

- `BlazorOffice/Program.cs` registers AG-UI hosting and maps `/ag-ui` to `FoundryAgentChatService.GetAgent()`. The service creates a `ChatClientAgent` using the repository's `Foundry:ApiUrl`, `Foundry:Model`, optional `Foundry:ApiKey`, Azure credentials, instruction file, and skills. This is not the sample's Responses API client, hosted web-search setup, or `AddChatClientAgent`/named-agent registration.
- `BlazorOffice.Client/Program.cs` runs in WebAssembly and configures `AGUIChatClient` as `IChatClient` over a browser `HttpClient` based at the app's origin, using the relative `ag-ui` endpoint. The app does not launch a separate console client/server pair.
- The repo's agent is not shown with the sample's `EnableInvocableFunctionBypassing` or session store. Do not assume the sample's mixed-tool continuation behavior is enabled here. The app's `/api/chat` handler is a separate JSON request/response path, not its AG-UI stream.
- `BlazorOffice.Tests/ChatFeatureTests.cs` tests configuration and the separate JSON handler, but does not establish that the sample's console flow or mixed-tool protocol is covered. Run the repository's existing tests with `dotnet test BlazorOffice.Tests\BlazorOffice.Tests.csproj`; add or update targeted AG-UI tests if changing this repository's streaming endpoint.

Adapt the sample's wire and server/client separation only when that is the intended design. For the existing Blazor path, keep the same-origin `ag-ui` route, repository credentials, and client/server responsibilities unless deliberately changing them. The repository currently does not show authentication middleware or endpoint authorization for `/ag-ui`; apply the security guidance above before exposing it beyond a trusted local environment.
