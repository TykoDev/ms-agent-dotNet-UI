# How to Embed the Dev UI in Your Own Host (NuGet package)

**Goal:** add the NetAgentDevUI playground to an existing ASP.NET Core app that already runs Microsoft Agent Framework agents — two lines of code, no separate frontend deployment.

This is **Option B** in the repo's two delivery models (Option A is the standalone `backend/` + `frontend/` dev app — see the [README](../../README.md#which-option)). The package lives in `src/NetAgentDevUI/`, targets **net8.0 + net10.0**, and depends only on `Microsoft.Agents.AI.Abstractions` plus the ASP.NET Core framework reference. The built Vue SPA is **embedded in the assembly** at build/pack time.

## 1. Install

```powershell
dotnet add package NetAgentDevUI
```

(Or, from this repo, reference `src/NetAgentDevUI/NetAgentDevUI.csproj` directly — see [Building from source](#building-the-package-from-source) below.)

## 2. The two lines

```csharp
var builder = WebApplication.CreateBuilder(args);

// Your existing Microsoft Agent Framework setup — keyed AIAgent registrations
// (the Microsoft.Agents.AI.Hosting AddAIAgent convention) are auto-discovered:
builder.Services.AddKeyedSingleton<AIAgent>("pirate", (sp, _) =>
    new ChatClientAgent(chatClient, instructions: "You are a pirate.", name: "Pirate"));

builder.Services.AddAgentDevUI();          // line one

var app = builder.Build();
app.MapAgentDevUI("/dev-ui");              // line two
app.Run();
```

Open `/dev-ui` — your registered agents appear in the playground with real-time token streaming, collapsible tool-activity chips, and per-conversation stop.

## What gets mapped

Everything lives under the prefix you choose (any prefix works — the served `index.html` gets an injected `<base href="{prefix}/">`):

| Route | What |
| --- | --- |
| `{prefix}/` | Embedded SPA, plus a deep-link fallback for client-side routes |
| `{prefix}/api/agents` | Your agents (auto-discovered keyed `AIAgent`s + explicit registrations) |
| `{prefix}/api/capabilities` | Feature discovery — core-only here: `agentEditing`/`tools`/`workflows`/`executors`/`settings` are all `false`, so the SPA hides those sections |
| `{prefix}/api/chat/{agentId}` | Start a streaming turn — returns `202`, deltas arrive over SignalR |
| `{prefix}/api/chat/{conversationId}/stop` | Cancel an in-flight turn |
| `{prefix}/chathub` | SignalR hub (server → client event `ReceiveMessageUpdate`) |

Multi-turn context is carried by framework `AgentSession`s, cached per conversation id in `IMemoryCache` with a **sliding idle timeout** (default 30 minutes).

## Options

```csharp
builder.Services.AddAgentDevUI(ui =>
{
    ui.AutoDiscoverAgents = true;                        // keyed AIAgent services (default: true)
    ui.AddAgent(myAgent, id: "support");                 // explicit instance (id defaults to Name, then Id)
    ui.AddAgent("billing", sp => BuildBillingAgent(sp)); // or a lazy factory over the container
    ui.ConversationIdleTimeout = TimeSpan.FromMinutes(30);
    ui.InlineToolEventsAsText = false;                   // default: structured toolCall/toolResult deltas
});
```

| Option | Default | Meaning |
| --- | --- | --- |
| `AutoDiscoverAgents` | `true` | Discover keyed `AIAgent` DI registrations automatically, regardless of registration order |
| `AddAgent(agent, id)` / `AddAgent(id, factory)` | — | Expose specific agents explicitly (works alongside auto-discovery) |
| `ConversationIdleTimeout` | 30 min | Sliding window before an idle conversation's session (and its history) is evicted |
| `InlineToolEventsAsText` | `false` | When `true`, tool activity is flattened into plain `text` deltas (legacy rendering) instead of structured `toolCall`/`toolResult` deltas |

## Custom agent sources

The default source adapts Microsoft Agent Framework agents from your container. To surface agents from anywhere else (remote catalogs, other frameworks), implement `IDevUIAgentSource` and register it **before** `AddAgentDevUI()`:

```csharp
builder.Services.AddSingleton<IDevUIAgentSource, MyCatalogAgentSource>();
builder.Services.AddAgentDevUI();
```

## Authentication

The package ships **no auth** — the mapped surface inherits whatever your host applies. `MapAgentDevUI` returns a convention builder covering the SPA, the API, *and* the SignalR hub, so one call secures everything:

```csharp
app.MapAgentDevUI("/dev-ui").RequireAuthorization("DevUiPolicy");
```

Never expose an unsecured mapping beyond localhost. See also [Deploying to Production](deploying-to-production.md#c-embedding-via-the-nuget-package-auth-is-your-hosts).

## Try it: the MinimalMafHost sample

`samples/MinimalMafHost/` is a ~100-line net10 host that registers two keyed `AIAgent`s (`echo` and `shouty`) over a local streaming echo chat client — **zero config, no secrets** — and calls the two drop-in lines (also the local smoke-test host):

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5990"
dotnet run --project samples/MinimalMafHost
```

Open <http://localhost:5990> (redirects to `/dev-ui`), pick *Echo*, and watch `started` → `text`… → `completed` deltas stream over the WebSocket at `/dev-ui/chathub`.

## Building the package from source

The SPA must exist as `frontend/dist/` **before** the package builds, or it won't be embedded (the build emits a warning and the UI route returns 503 guidance — the API still works):

```powershell
Set-Location frontend; pnpm install; pnpm build; Set-Location ..
dotnet build NetAgentDevUI.sln            # builds CLI + backend + package + sample
dotnet pack src/NetAgentDevUI/NetAgentDevUI.csproj -c Release -o artifacts/packages
```

> **Important:** when building the SPA for embedding, `VITE_API_BASE` must be **unset** (see below).

## Troubleshooting

| Symptom | Cause / fix |
| --- | --- |
| `{prefix}/` returns **503** with setup guidance | The SPA was not embedded — `frontend/dist/index.html` didn't exist when `src/NetAgentDevUI` was built (the build logs a warning). Build the frontend (`pnpm -C frontend install && pnpm -C frontend build`), then rebuild/repack the package. API endpoints and the hub work regardless. |
| UI loads but calls the wrong backend / cross-origin errors | `VITE_API_BASE` was set when the embedded SPA was built. In embedded mode it must be **unset** so the app uses same-origin URLs resolved from the injected `<base href>`. (Conversely, for the standalone dev setup it must be *set*, e.g. `http://localhost:5158`.) See `frontend/.env.example`. |
| UI shows only Playground and Agents | Expected — capability discovery. The package's `api/capabilities` enables only the core chat + agents surface; the SPA hides tools/workflows/executors/settings. Use the standalone backend (Option A) for those. |
| No agents appear | No keyed `AIAgent` registrations were found and no explicit `AddAgent(...)` was made. Check `AutoDiscoverAgents` is `true`, or register a custom `IDevUIAgentSource`. |
| Agent editing controls missing | Expected — the package surface is read-only (`agentEditing: false`); agents come from your host's code, not a mutable registry. |
| Unknown `{prefix}/api/...` path | Returns 404 (only the routes in the table above exist under the prefix). |
