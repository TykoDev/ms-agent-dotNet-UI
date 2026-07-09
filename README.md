# NetAgentDevUI

**A developer UI and playground for building, testing, and running AI agents on the Microsoft Agent Framework — as a standalone dev app or a two-line NuGet drop-in for your own host.**

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Vue](https://img.shields.io/badge/Vue-3.5-4FC08D?logo=vuedotjs&logoColor=white)
![Vite](https://img.shields.io/badge/Vite-8-646CFF?logo=vite&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-green)
![Status](https://img.shields.io/badge/status-pre--release-orange)

## Overview

NetAgentDevUI ([TykoDev/ms-agent-dotNet-UI](https://github.com/TykoDev/ms-agent-dotNet-UI)) gives developers working with the [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) (`Microsoft.Agents.AI` 1.13.0) a complete local environment: an ASP.NET Core backend that runs the **real framework** — `ChatClientAgent`s over your configured `IChatClient`, framework-managed `AgentSession`s for multi-turn context, and native function tools — plus a Vue 3 web UI with streaming chat over SignalR, and a minimal CLI for testing the SDK in isolation. It runs out of the box with **zero configuration and zero secrets** — connect an Azure AI endpoint when you're ready for live model responses. It is a **localhost development tool by design** (no auth, HTTP only — see [SECURITY.md](SECURITY.md)).

It ships in **two forms** from one repo:

- **Option A — Standalone dev app**: run `backend/` + `frontend/` locally for the full feature set — agent CRUD, tools, workflows, executors, and settings.
- **Option B — NuGet drop-in (`NetAgentDevUI`)**: embed the dev UI into your own ASP.NET Core host that already registers Microsoft Agent Framework agents — two lines of code, SPA included.

## Which option?

| | **Option A — Standalone app** | **Option B — NuGet drop-in** |
| --- | --- | --- |
| You are… | Exploring/authoring agents, tools, and workflows | Already running Microsoft Agent Framework in your own ASP.NET Core host |
| Setup | Clone repo, run backend + Vite dev server | Reference the `NetAgentDevUI` package, add two lines |
| Features | Everything: agent CRUD, tools, workflows, executors, settings | Core: streaming chat playground + read-only agents (the UI auto-hides the rest) |
| Agents come from | The backend's in-memory registry (create via UI/REST) | Your host's keyed `AIAgent` registrations (auto-discovered) |
| Auth | None — localhost only | Inherits your host's; secure with `.RequireAuthorization(...)` |

## Option A — Standalone dev app

**Prerequisites:** .NET SDK 10.x · Node.js `>=24.18.0` (24 LTS) · pnpm (`corepack enable`)

```powershell
# 1. Clone and build
git clone https://github.com/TykoDev/ms-agent-dotNet-UI.git
Set-Location ms-agent-dotNet-UI
dotnet restore
Set-Location frontend; corepack enable; pnpm install; Set-Location ..

# 2. Run the backend (terminal 1) — http://localhost:5158
dotnet run --project backend/NetAgentDevUI.Backend.csproj

# 3. Run the frontend (terminal 2) — http://localhost:5173
Set-Location frontend; pnpm dev
```

Open <http://localhost:5173> — the UI is fully functional immediately (chat returns setup guidance until Azure is configured).

**Optional — enable live chat:**

```powershell
Copy-Item backend/appsettings.Development.Example.json backend/appsettings.Development.json
# edit it: AzureAI.Enabled=true, Endpoint, Model — then:
$env:AZUREAI__APIKEY = "<your-key>"
```

**Key features:**

- 💬 **Streaming chat playground** — real-time token streaming over SignalR, with collapsible tool-activity chips, per-conversation stop/reset, and a built-in debug panel.
- 🤖 **Agent management** — create and edit agents (instructions, temperature, tool and workflow assignments) via UI or REST; runs on the Microsoft Agent Framework against Azure OpenAI *or* Azure AI Foundry endpoints.
- 🧰 **Pluggable tools** — web search (Bing + Brave, with single/parallel provider modes), Azure AI Search knowledge base, workflow runner, and result formatting — exposed to agents as **native function tools** and executed live inside chat streams.
- 🗂️ **Workflow catalog** — 8 shipped templates (YAML and C#) with Mermaid diagrams rendered in-browser; create and visualize your own.
- 🔭 **Environment transparency** — a Settings view showing exactly what the backend sees, with all secrets masked, plus OpenTelemetry tracing hooks.

**Try the CLI quickstart:**

```powershell
dotnet run --project AgentQuickstartCli.csproj -c Release -- "Write a limerick about agents"
```

## Option B — NuGet drop-in (`NetAgentDevUI`)

For teams already hosting Microsoft Agent Framework agents in their own ASP.NET Core app. The package (in [`src/NetAgentDevUI/`](src/NetAgentDevUI/README.md), targets net8.0 + net10.0, depends only on `Microsoft.Agents.AI.Abstractions`) embeds the built SPA in the assembly — no separate frontend deployment:

```csharp
builder.Services.AddAgentDevUI();   // auto-discovers your keyed AIAgent registrations
// ...
app.MapAgentDevUI("/dev-ui");       // SPA + API + SignalR hub, all under one prefix
```

That maps `{prefix}/` (the SPA, with deep-link fallback), `{prefix}/api/agents`, `{prefix}/api/capabilities`, `{prefix}/api/chat/{agentId}` (+ `/stop`), and the `{prefix}/chathub` SignalR hub. The SPA calls `api/capabilities` at boot and **auto-hides sections your host doesn't support** — a minimal host shows just the chat playground and a read-only agents view.

**Securing it** — the package ships no auth; attach your host's policy to the whole surface:

```csharp
app.MapAgentDevUI("/dev-ui").RequireAuthorization("DevUiPolicy");
```

**Try the sample host** — [`samples/MinimalMafHost/`](samples/MinimalMafHost/Program.cs) is a ~100-line host with two zero-config echo agents (no secrets, streams locally):

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5990"
dotnet run --project samples/MinimalMafHost
# then open http://localhost:5990/dev-ui
```

Full adoption guide (options, custom agent sources, troubleshooting): [Embedding the Dev UI](docs/guides/embedding-dev-ui.md).

## 📚 Documentation

**Full documentation lives in [`docs/`](docs/index.md)**, organized by the [Diátaxis](https://diataxis.fr/) model:

| | |
| --- | --- |
| 🚀 [Getting Started](docs/getting-started/01-installation.md) | Installation → configuration → full dev environment |
| 🛠️ [How-To Guides](docs/guides/run-tests.md) | Run tests, embed the dev UI, deploy, monitoring, development planning |
| 💡 [Concepts](docs/concepts/architectural-overview.md) | Architecture (with diagrams) and the security model |
| 📖 [Reference](docs/reference/api-endpoints.md) | API endpoints, data model, env vars, commands, dependencies |

AI agents and copilots: start with [AGENTS.md](AGENTS.md).

## How to contribute

Contributions are welcome — bug reports, features, docs, and especially test infrastructure. Read [CONTRIBUTING.md](CONTRIBUTING.md) for setup, branching, and PR guidelines, and [CONDUCT.md](CONDUCT.md) for community standards. Security issues go through [private reporting](SECURITY.md), never public issues.

## License

Released under the [MIT License](LICENSE) — © 2026 TykoTech.
