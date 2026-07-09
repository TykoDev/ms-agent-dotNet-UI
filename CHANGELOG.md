# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

**Microsoft Agent Framework integration (2026-07):**

- **MAF runtime** (`backend/Services/MafAgentRuntime.cs`): the backend now runs the real Microsoft Agent Framework (`Microsoft.Agents.AI` 1.13.0). Agent definitions are materialized as `ChatClientAgent`s over the configured `IChatClient`; conversations map to framework `AgentSession`s (multi-turn context is framework-managed); declared tool ids are exposed as native function tools (`AIFunctionFactory.Create`) wrapping the existing executor pipeline (web search Bing/Brave, knowledge base, `run_workflow`, `format_web_results`).
- **`GET /api/capabilities`** (`CapabilitiesController`): feature-discovery endpoint returning per-capability flags, available runtimes, `liveModelConfigured`, and framework name/package/version — all capabilities true on the full backend.
- **SignalR delta types `toolCall` and `toolResult`** alongside `started`/`text`/`completed`/`error`: structured tool-activity events (`{callId,name,arguments}` / `{callId,result}`).
- **NuGet middleware package `NetAgentDevUI`** (`src/NetAgentDevUI/`, 0.1.0 pre-release, net8.0 + net10.0): drop-in dev UI for any ASP.NET Core Microsoft Agent Framework host — `services.AddAgentDevUI()` + `app.MapAgentDevUI("/dev-ui")` map the embedded SPA (with injected `<base href>` for any mount path), `api/agents`, `api/capabilities` (core-only), `api/chat` start/stop, and the SignalR hub under one prefix. Keyed `AIAgent` DI registrations are auto-discovered; custom sources via `IDevUIAgentSource`; options for explicit agents, conversation idle timeout (IMemoryCache, 30-minute sliding default), and legacy inline tool-event rendering. No auth shipped — hosts attach policies via the returned convention builder (`.RequireAuthorization(...)`).
- **Sample host `samples/MinimalMafHost/`**: ~100-line net10 web app with two keyed `AIAgent`s over a local streaming echo chat client — the zero-config drop-in reference and local smoke-test host.
- **Capability-driven frontend**: `capabilities.store.js` loads `/api/capabilities` at boot and hides nav sections/routes for disabled capabilities (graceful all-enabled fallback when the endpoint is absent); tool-activity chips render `toolCall`/`toolResult` deltas as collapsible entries in the transcript; base-path support via `runtime-config.js` (`VITE_API_BASE` for standalone/dev, same-origin relative to the injected `<base href>` when embedded); `vite.config.js` uses relative asset URLs.

**Initial build:**

- **Backend** (`NetAgentDevUI.Backend`, ASP.NET Core / .NET 10):
  - REST API with six controllers: `api/agents` (in-memory registry with POST-upsert), `api/chat` (streaming start/stop), `api/tools` (catalog, custom registration, enable toggles), `api/workflows` (file-backed template catalog with create + visualize), `api/executors` (per-tool provider/mode config), `api/settings` (masked environment snapshot).
  - SignalR `ChatHub` at `/chathub` with conversation-group streaming (`ReceiveMessageUpdate` deltas: `started`/`text`/`completed`/`error`).
  - Azure AI chat runtime via `Microsoft.Extensions.AI` supporting both Azure OpenAI and Azure AI Foundry endpoints, with a stub runtime fallback when `AzureAI:Enabled=false` so the app always runs without secrets.
  - Tool execution pipeline: `ToolRouter`, executors for web search (Bing + Brave with single/parallel provider modes), Azure AI Search knowledge base, workflow runner (search → fetch → KB packet), and web-result formatting.
  - Workflow catalog with 8 shipped templates (YAML and C# definitions, Mermaid diagrams) and runtime creation persisted to disk.
  - OpenTelemetry tracing hooks (ASP.NET Core + HttpClient instrumentation; exporter left to the operator).
  - Development-only OpenAPI document; CORS policy for the local Vite origins; sample "Jack Sparrow" agent seeded at startup.
- **Frontend** (Vue 3 + Vite 8 + Pinia + Tailwind CSS 4):
  - Five views: Playground (streaming chat with debug panel, stop/reset), Workflows (catalog + client-side Mermaid-subset SVG renderer + create), Agents (directory with create/edit and tool/workflow assignment), Tools (catalog, registration, enable toggles), Settings (executors, masked env vars, environment summary).
  - SignalR client with automatic reconnect and conversation-group rejoin; theme (dark/light) and font-scale preferences persisted to `localStorage`.
- **CLI** (`AgentQuickstartCli`): minimal .NET 10 console quickstart for `Microsoft.Agents.AI` (local echo agent, no configuration required).
- **Samples**: agent function descriptors (`samples/functions/`) and workflow templates with diagrams (`samples/workflows/`).
- **Tooling & docs**: `.editorconfig`, comprehensive Diátaxis documentation under `docs/` (tutorials, how-to guides, concepts, reference), `AGENTS.md` consolidated agent/copilot guidelines, issue/PR templates, `CODEOWNERS`, MIT license.

### Changed

- `runtimeKind` default is now `maf` (`AgentRuntimeKinds.Maf`); `azure` remains accepted as a legacy alias that resolves to the MAF runtime. The seeded "Jack Sparrow" agent uses `maf`.
- Frontend URL resolution moved to `runtime-config.js`: `VITE_API_BASE` when set (standalone/dev), otherwise same-origin relative to the injected `<base href>` (embedded mode). `.env.example` documents `VITE_API_BASE` as standalone/dev-only.
- Node.js baseline raised from `^20.19.0 || >=22.12.0` to `>=24.18.0` (current Active LTS "Krypton") across `frontend/package.json` engines and all docs.
- `Microsoft.OpenApi` bumped 2.7.5 → 2.10.0 (latest 2.x; the 3.x line still breaks the AspNetCore.OpenApi source generator).

### Removed

- Hand-rolled `AzureAgentRuntime` (`backend/Services/AzureAgentService.cs`) and its fenced ```` ```tool ```` text protocol (regex-parsed tool blocks with a restart loop) — replaced by the Microsoft Agent Framework's native function-calling loop in `MafAgentRuntime`.
- Gallery feature removed entirely: the `GET /api/gallery` endpoint (`GalleryController`), the `IGalleryService`/`GalleryService` service, and the `GalleryItem`/`GalleryResponse` models, plus the dead `getGallery()` call in the frontend `api.service.js`. It was never consumed by the shipped SPA.
- GitHub Actions CI workflow (`.github/workflows/ci.yml`) removed — the build, lint, pack, and sample-host smoke checks are now run locally as pre-commit verification (see [CONTRIBUTING.md](CONTRIBUTING.md) and [docs/guides/run-tests.md](docs/guides/run-tests.md)).

### Security

- Secrets policy enforced by design: tracked config ships empty values, local settings and `.env*` files are gitignored (templates only), API keys flow through environment variables, and `GET /api/settings` masks all key material server-side.
- `Microsoft.OpenApi` pinned to a patched 2.x (currently 2.10.0) to clear a transitive vulnerability (NU1903 / GHSA-v5pm-xwqc-g5wc).
- The `NetAgentDevUI` package ships no authentication and inherits the host's security; the supported control is `.RequireAuthorization(...)` on the `MapAgentDevUI` return value (see [SECURITY.md](SECURITY.md)).

<!--
Release template — copy when cutting a version:

## [x.y.z] - YYYY-MM-DD

### Added
### Changed
### Deprecated
### Removed
### Fixed
### Security
-->
