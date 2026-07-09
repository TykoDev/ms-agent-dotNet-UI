# Copilot Instructions — NetAgentDevUI

> **Read [AGENTS.md](../AGENTS.md) first.** It is the consolidated reference for this repo — personas, code patterns, file structure, dependencies, configuration, and core components. This file is only the short version.

## What this repo is

A development UI for the **Microsoft Agent Framework** (`Microsoft.Agents.AI`), with three deliverables in one solution (`NetAgentDevUI.sln`, 4 projects):

1. **Standalone dev app** — ASP.NET Core (.NET 10) backend (`backend/`, localhost:5158) + Vue 3/Vite SPA (`frontend/`, dev server 5173). Full feature set: agents, tools, workflows, executors, settings.
2. **NuGet middleware package** (`src/NetAgentDevUI/`, net8.0 + net10.0) — drop-in dev UI for any ASP.NET Core MAF host: `AddAgentDevUI()` + `MapAgentDevUI("/dev-ui")`. The built SPA (`frontend/dist`) is **embedded in the assembly**.
3. **Sample host + CLI** — `samples/MinimalMafHost/` (zero-config reference host, local smoke test) and `AgentQuickstartCli.csproj`.

## Golden rules

- **Never commit secrets.** API keys live in environment variables (`AZUREAI__APIKEY`, `SEARCH__*__APIKEY`, `KNOWLEDGEBASE__*__APIKEY`) or gitignored local files (`backend/appsettings.Development.json`, `frontend/.env.development`). Only `*.Example` / `.env.example` templates are tracked. `GET /api/settings` masks keys — keep it that way.
- **`.editorconfig` is authoritative.** C#: 4-space indent, Allman braces, `System` usings first. JS/Vue/JSON/YAML: 2-space indent. LF endings. ESLint flat config for the frontend; no Prettier.
- **Conventional Commits** (`feat:`, `fix:`, `docs:`, `chore:`, `ci:`); branch from `main` (`feature/…`, `bugfix/…`); one logical change per PR; add a `CHANGELOG.md` entry under `[Unreleased]`.
- **Builds that must pass** (required local verification, in order — ordering matters; there is no CI, run these before pushing):
  1. `pnpm lint && pnpm build` in `frontend/` — **frontend before package**, because `dist` is embedded;
  2. `dotnet build NetAgentDevUI.sln -c Release`;
  3. `dotnet pack src/NetAgentDevUI/NetAgentDevUI.csproj -c Release`;
  4. run `samples/MinimalMafHost` and verify `/dev-ui/api/capabilities` (`"runtimes":["maf"]`), `/dev-ui/api/agents` (`"id":"echo"`), and the injected `<base href="/dev-ui/">`.
- **Wire-protocol / capability contract discipline.** SignalR deltas are `started`/`text`/`toolCall`/`toolResult`/`completed`/`error`; `GET /api/capabilities` gates the SPA. Any change to these contracts must update the SPA in the same PR and work for **both** variants: the full backend (all capabilities true) and the package's core-only surface (chat + read-only agents).
- **No auth assumptions in the package.** `NetAgentDevUI` ships no authentication; hosts secure it with `.RequireAuthorization(...)` on the `MapAgentDevUI` return value. Never bake in an auth scheme, and never suggest exposing an unsecured mapping beyond localhost.
- **Tools are MAF function tools.** The old fenced ```` ```tool ```` text protocol is gone — tools are `AIFunctionFactory.Create` wrappers over `IToolExecutor` (see `backend/Services/MafAgentRuntime.cs`, `BuildTools`). Tools fail soft: explanatory payloads, never throwing into a live stream.
- **Public API in `src/NetAgentDevUI/` needs XML doc comments**, and its only dependencies are `Microsoft.Agents.AI.Abstractions` + the ASP.NET Core framework reference — don't add more.

## Where to look

- [AGENTS.md](../AGENTS.md) — full patterns, file tree, invariants, core components.
- [CONTRIBUTING.md](../CONTRIBUTING.md) — setup, verification suite, PR process.
- [SECURITY.md](../SECURITY.md) — dual security posture, secrets policy, reporting.
- [CHANGELOG.md](../CHANGELOG.md) — what changed; add your entry under `[Unreleased]`.
- `docs/` — Diátaxis documentation; update `docs/reference/*` for endpoint/config/dependency changes.
