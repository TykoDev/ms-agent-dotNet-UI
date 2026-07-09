# Architectural Overview

This document explains how NetAgentDevUI is put together and *why* it is built the way it is. For endpoint-by-endpoint detail, see the [API Endpoints Reference](../reference/api-endpoints.md); for exact types, the [Data Model Reference](../reference/data-model.md).

![Architecture diagram](../assets/architecture-diagram.svg)

## The components

```mermaid
graph LR
    subgraph Browser
        FE["Frontend SPA<br/>Vue 3 + Vite + Pinia<br/>:5173"]
    end
    subgraph "Backend · ASP.NET Core :5158"
        API["REST Controllers<br/>/api/*"]
        HUB["ChatHub (SignalR)<br/>/chathub"]
        SVC["Services<br/>(singletons, MAF runtime)"]
    end
    PKG["NetAgentDevUI package<br/>src/NetAgentDevUI<br/>(embeds the built SPA)"]
    CLI["AgentQuickstartCli<br/>.NET console"]
    AZ["Azure AI<br/>(OpenAI / Foundry)"]
    SRCH["Bing / Brave<br/>Web Search"]
    KB["Azure AI Search<br/>(knowledge base)"]

    FE -- "fetch (REST)" --> API
    FE <-- "WebSocket" --> HUB
    API --> SVC
    SVC -- "IChatClient" --> AZ
    SVC --> SRCH
    SVC --> KB
    FE -. "frontend/dist embedded at build" .-> PKG
    CLI -.->|"standalone; shares no code"| CLI
```

**AgentQuickstartCli** (repo root) is a deliberately minimal console app for experimenting with the `Microsoft.Agents.AI` SDK in isolation — currently a local echo agent with no configuration or network dependencies. It shares no code with the backend; it exists so SDK behavior can be tested without the web stack in the way.

**The backend** (`backend/`) is an ASP.NET Core 10 app exposing seven REST controllers (`agents`, `chat`, `capabilities`, `tools`, `workflows`, `executors`, `settings`) and one SignalR hub (`/chathub`). All business logic lives in interface-based singleton services — there is no database. Agent execution runs on the **real Microsoft Agent Framework** (`Microsoft.Agents.AI` 1.13.0) — see [the runtime section](#the-runtime-microsoft-agent-framework-vs-stub) below.

**The frontend** (`frontend/`) is a Vue 3 SPA (Vite 8, Pinia, Vue Router, Tailwind CSS 4) with five lazy-loaded views: Playground (chat), Workflows, Agents, Tools, and Settings. In the standalone setup it talks to the backend cross-origin via a single `VITE_API_BASE` URL — no dev-server proxy — which is why the backend carries an explicit `DevCors` policy for the two localhost:5173 origins. When `VITE_API_BASE` is unset (`src/services/runtime-config.js`), the SPA instead uses same-origin URLs resolved from the document's `<base href>` — that is how the [NuGet middleware](#the-nuget-middleware-package-a-second-delivery-of-the-same-spa) hosts the same bundle under any path prefix. At boot the SPA calls `GET /api/capabilities` and hides nav sections and routes for capabilities the host doesn't enable (with a graceful all-enabled fallback if the endpoint is missing).

There is also a **fourth component**: `src/NetAgentDevUI/`, a NuGet middleware package that drops the same SPA + a core chat API into *any* ASP.NET Core host running Microsoft Agent Framework agents — [its own section below](#the-nuget-middleware-package-a-second-delivery-of-the-same-spa).

## Why REST + SignalR, not just REST

Chat is a streaming problem. Rather than long-polling or chunked HTTP responses, the design splits the concern:

- **REST kicks things off**: `POST /api/chat/{agentId}` validates the request and returns `202 Accepted` immediately.
- **SignalR delivers the stream**: the backend pushes `ChatDelta` messages (`started` → `text`/`toolCall`/`toolResult`… → `completed`/`error`) to the SignalR **group named after the conversation id**. The client joins that group on connect (`JoinConversation`), so multiple tabs on the same conversation would all receive the stream.

```mermaid
sequenceDiagram
    participant UI as PlaygroundView
    participant Store as chat.store
    participant Hub as ChatHub /chathub
    participant Ctrl as ChatController
    participant Rt as MafAgentRuntime
    participant AZ as Azure AI

    UI->>Store: send()
    Store->>Hub: JoinConversation(convId)
    Store->>Ctrl: POST /api/chat/{agentId}
    Ctrl-->>Store: 202 Accepted
    Ctrl->>Rt: StartStreamAsync (background)
    Rt->>AZ: streaming completion
    loop each token / tool call
        Rt-->>Hub: ChatDelta
        Hub-->>Store: ReceiveMessageUpdate
        Store-->>UI: append text
    end
    Rt-->>Hub: ChatDelta(completed)
```

A deliberate subtlety: the background stream runs with `CancellationToken.None`, **not** the HTTP request's token. The 202 response would otherwise cancel the stream the moment the POST completed. Cancellation is instead explicit — `POST /api/chat/{conversationId}/stop` cancels a per-conversation `CancellationTokenSource` held by `AgentExecutionService`.

## The runtime: Microsoft Agent Framework vs. stub

Startup composition switches on a single flag:

- `AzureAI:Enabled=true` → `IChatClient` is built (Azure OpenAI or Foundry, chosen by endpoint host) and `MafAgentRuntime` is registered — the **real Microsoft Agent Framework** runtime.
- `AzureAI:Enabled=false` (default) → `StubAgentRuntime` is registered instead, which streams back a friendly *"here's how to configure Azure"* error delta.

This is the project's most important ergonomic decision: **the app always runs**. A new contributor gets a working UI, seeded sample agent, tools view, and workflow catalog with zero secrets; only live model output requires configuration. Both runtimes implement `IAgentRuntime` keyed by `RuntimeKind` — `"maf"` (`AgentRuntimeKinds.Maf`) is the framework runtime; `"azure"` survives as a **legacy alias** that resolves to it.

Inside `MafAgentRuntime` (`backend/Services/MafAgentRuntime.cs`):

- Each `AgentDefinition` is materialized as a framework **`ChatClientAgent`** over the configured `IChatClient` (cached per agent id; rebuilt when the definition is upserted).
- Each conversation maps to a framework **`AgentSession`** — multi-turn context is carried by the framework rather than rebuilt per request.
- The agent's declared tool ids are exposed as **real function tools** (`AIFunctionFactory.Create`) wrapping the existing executor pipeline, so the framework's native function-calling loop drives tool use. (This replaced the deleted `AzureAgentService`, a hand-rolled runtime that regex-parsed fenced ```` ```tool ```` JSON blocks out of the model's text.)
- Tool activity surfaces in the stream as structured **`toolCall`/`toolResult` deltas** alongside `started`/`text`/`completed`/`error` — the frontend renders them as collapsible chips in the transcript.

The `GET /api/capabilities` endpoint (`CapabilitiesController`) advertises which runtimes and UI sections the host supports (`runtimes: ["maf"]`, plus framework name/package/version); on the full backend everything is enabled.

## Tool execution: native function tools over the executor pipeline

`MafAgentRuntime` hands the framework a set of `AIFunction` tools built from the agent's declared tool ids. When the model calls one, the framework invokes the wrapper, which:

1. Resolves an executor via `IToolRouter` (`search`, `knowledge-base`, `run_workflow`, `format_web_results`; `search-bing`/`search-brave` alias to `search`).
2. Executes it and returns the result into the framework's function-calling loop — the model continues with the tool output in context.
3. Emits `toolCall`/`toolResult` deltas so the UI can show the call's name, arguments, and result live.

```mermaid
graph TD
    RT[MafAgentRuntime] -->|"AIFunction call"| TR[ToolRouter]
    TR --> SE["SearchToolExecutor<br/>(name: search)"]
    TR --> KE["KnowledgeBaseToolExecutor<br/>(name: knowledge-base)"]
    TR --> WE["RunWorkflowToolExecutor<br/>(name: run_workflow)"]
    TR --> FE2["FormatResultsToolExecutor<br/>(name: format_web_results)"]
    SE --> CW["ConfigurableWebSearchProvider"]
    CW -->|single or parallel| BING[BingWebSearchProvider]
    CW --> BRAVE[BraveWebSearchProvider]
    KE --> AIS[AzureAISearchProvider]
    WE --> SWR[SimpleWorkflowRunner]
    SWR --> CW
    SWR --> AIS
    SWR -->|"fetch top pages"| WEB[(web pages)]
```

The **executor configuration** layer (`ExecutorConfigService`, surfaced in Settings → Tool Executors and `api/executors`) decides *which provider(s)* a tool uses and whether providers run in `single` or `parallel` mode — parallel mode queries both search engines and merges results deduplicated by URL. Tool *availability* is config-presence-driven (a search tool is enabled iff its API key exists), with user overrides held in `ToolStateService`.

## State model: in-memory by default, files where it matters

| State | Storage | Rationale |
| --- | --- | --- |
| Agents | in-memory `ConcurrentDictionary` (seeded with one sample) | Dev tool; fast iteration beats durability. Restart = clean slate. |
| Tool catalog & enable overrides | in-memory | Same. |
| Executor configs | in-memory (seeded from config presence) | Same. |
| **Workflow catalog** | **files** under `samples/workflows/` (`catalog.json`, `definitions/`, `diagrams/`) | Workflow definitions are *authored artifacts* worth keeping; also lets the repo ship 8 curated templates (YAML and C# dialects, each with a Mermaid diagram). |

`WorkflowCatalogService.CreateAsync` is the only code path that writes to disk. Because every service is a **singleton** and state is process-local, the backend is single-instance by construction — a constraint to remove (via real storage) before any scaled deployment.

## The NuGet middleware package: a second delivery of the same SPA

`src/NetAgentDevUI/` packages the dev UI as a **drop-in middleware** for any ASP.NET Core host that runs Microsoft Agent Framework agents (`builder.Services.AddAgentDevUI()` + `app.MapAgentDevUI("/dev-ui")` — see the [embedding guide](../guides/embedding-dev-ui.md)). Its architecture in four decisions:

1. **Embedded SPA.** The built `frontend/dist/` bundle is compiled into the assembly as embedded resources at build/pack time (with a build warning + a 503 UI route if `dist` is missing — the API keeps working). `index.html` is served with an injected `<base href="{prefix}/">`, so the same bundle works under any mount path with same-origin relative URLs — no `VITE_API_BASE`, no CORS.
2. **Keyed `AIAgent` discovery.** The default `IDevUIAgentSource` (`MafAgentSource`) enumerates the host container's keyed `AIAgent` registrations (the `AddAIAgent` hosting convention) regardless of registration order, merged with any explicit `options.AddAgent(...)` entries. Hosts can replace the source entirely by registering their own `IDevUIAgentSource` before `AddAgentDevUI()`.
3. **202-and-detach chat.** `POST {prefix}/api/chat/{agentId}` returns `202 Accepted` immediately; `ConversationRunManager` runs the framework `AgentSession` turn in the background (sessions cached in `IMemoryCache` with a sliding `ConversationIdleTimeout`, default 30 min) and pushes deltas to the SignalR group — the same detached-stream design as the standalone backend, including explicit stop via `.../stop`.
4. **Capability-scoped UI.** Its `{prefix}/api/capabilities` reports core-only capabilities (`agentEditing`/`tools`/`workflows`/`executors`/`settings` all `false`), so the SPA renders just the chat playground and a read-only agents view. No auth ships in the package; `MapAgentDevUI` returns a convention builder so the host secures the whole surface with one `.RequireAuthorization(...)`.

The package targets net8.0 + net10.0 and depends only on `Microsoft.Agents.AI.Abstractions` — hosts bring their own concrete agent implementations. `samples/MinimalMafHost/` is the reference host (two zero-config echo agents; the local smoke test).

## Frontend architecture

- **State**: five Pinia stores (`chat`, `agent-directory`, `tools`, `workflows`, `capabilities`) own server data; views stay thin. The Settings view calls the API directly since its data is read-mostly and page-scoped. The `capabilities` store loads `GET /api/capabilities` once at boot and gates nav items, routes, and controls (e.g. agent editing is hidden when `agentEditing: false`).
- **API access**: a single `ApiService` class wraps all `fetch` calls and owns the SignalR connection lifecycle (auto-reconnect, group re-join on reconnect). URL resolution lives in `src/services/runtime-config.js`: `VITE_API_BASE` when set (dev/standalone), otherwise same-origin relative to the injected `<base href>` (embedded mode).
- **Tool activity**: `toolCall`/`toolResult` deltas render as collapsible chips in the chat transcript (tool name, running/done state, expandable arguments and result JSON).
- **Diagrams**: workflow visualizations render client-side through a small hand-rolled Mermaid-subset renderer (`workflowDiagramRenderer.js`) rather than shipping the full Mermaid library — supports `graph`/`flowchart` and `sequenceDiagram`, which covers every shipped template.
- **UI preferences** (theme, font scale) persist in `localStorage` and apply as `data-*` attributes on `<html>` before mount to avoid theme flash.

## Observability

OpenTelemetry tracing (ASP.NET Core + HttpClient instrumentation, always-on sampler) is registered but exporter-less by default — a hook, not a solution. See [Setting Up Monitoring](../guides/setting-up-monitoring.md).

## Design decisions worth knowing before changing things

1. **No authentication, localhost-only** — a scoping decision, not an oversight. See the [Security Model](security-model.md).
2. **Everything singleton, ad-hoc `IConfiguration` reads** — no `IOptions<T>` binding; simple and uniform, at the cost of no config hot-reload semantics.
3. **POST-as-upsert for agents** — `POST /api/agents` creates *or updates*; the frontend uses it for both paths.
4. **Samples as data, not code** — `backend/samples/**/*.cs` workflow definitions are excluded from compilation and copied to output as content; they are display/templating artifacts.
5. **Two YAML workflow dialects** exist in the catalog (Copilot/PowerFx-style `kind: Workflow` and a custom step-graph style) — the catalog stores and visualizes definitions; it does not execute the YAML.
