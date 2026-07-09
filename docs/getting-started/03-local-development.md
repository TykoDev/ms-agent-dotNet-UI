# 03 — Local Development Environment

Comprehensive guide for setting up and running the complete local development environment. Builds on [01 — Installation](01-installation.md) and [02 — Configuration](02-configuration.md).

## Development prerequisites

### Required software

| Software | Version | Notes |
| --- | --- | --- |
| .NET SDK | 10.x | Backend + CLI |
| Node.js | `>=24.18.0` (24 LTS) | 24 LTS baseline |
| pnpm | `11.10.0` (pinned) | Activate via `corepack enable` |
| Git | any recent | — |

### Recommended editor setup

**VS Code** is the primary editor for this project:

- **Vue.volar** — the official Vue language extension (recommended in `frontend/.vscode/extensions.json`).
- **C# Dev Kit** (or the base C# extension) for the backend and CLI.
- The repo ships an `.editorconfig` that VS Code honors automatically: 4-space indent + Allman braces for C#, 2-space indent for JS/Vue/JSON/YAML, LF line endings, final newline.

There is **no Prettier** in this project — ESLint covers correctness rules only (Vue "essential" preset); formatting is left to the editor and `.editorconfig`.

## Backend development

The backend is `backend/NetAgentDevUI.Backend.csproj` (ASP.NET Core 10, controllers + SignalR).

### Environment setup

No virtual environment is needed — the .NET SDK manages everything:

```powershell
dotnet restore
dotnet build backend/NetAgentDevUI.Backend.csproj
```

### Running

```powershell
# Standard run — listens on http://localhost:5158 (from Properties/launchSettings.json)
dotnet run --project backend/NetAgentDevUI.Backend.csproj
```

The single launch profile is `http` with `ASPNETCORE_ENVIRONMENT=Development`. There is no HTTPS profile — the tool is localhost-only by design.

### Hot reloading

```powershell
dotnet watch --project backend/NetAgentDevUI.Backend.csproj
```

`dotnet watch` applies C# hot reload where possible and restarts the process otherwise.

### State and data

- **Agents, tools, executor configs are in-memory** — they reset on every backend restart. One sample agent (`pirate` / "Jack Sparrow") is re-seeded at startup.
- **Workflows are file-backed** — the workflow catalog lives in `backend/samples/workflows/` (`catalog.json` + `definitions/` + `diagrams/`) and creating a workflow through the API writes files there. This is the only place the backend writes to disk.

### Debugging

- In VS Code, F5 with the C# extension attaches to the backend; set breakpoints in controllers/services as usual.
- In Development, the OpenAPI document is served at `http://localhost:5158/openapi/v1.json` (JSON only — no Swagger UI is wired up).
- `backend/NetAgentDevUI.Backend.http` can be used with the REST Client extension, though note its `weatherforecast` request is a stale scaffold leftover; use the routes in the [API Endpoints Reference](../reference/api-endpoints.md).
- OpenTelemetry tracing (ASP.NET Core + HttpClient instrumentation) is registered with an always-on sampler but **no exporter** — see [Setting Up Monitoring](../guides/setting-up-monitoring.md) to actually see traces.

## Frontend development

The frontend is a Vue 3 SPA in `frontend/` built with Vite 8, Pinia, Vue Router, Tailwind CSS 4, and `@microsoft/signalr`.

### Environment setup

```powershell
corepack enable          # once per machine — activates pinned pnpm 11.10.0
Set-Location frontend
pnpm install
Copy-Item .env.example .env.development   # if you haven't already
```

### Development server

```powershell
pnpm dev
```

Runs on `http://localhost:5173` with `strictPort: true` (it will **fail rather than move** to another port, because the backend CORS policy is bound to 5173). Vite provides HMR out of the box; `vite-plugin-vue-devtools` is enabled.

### Environment variables

The only variable is `VITE_API_BASE` (default `http://localhost:5158`), resolved in `src/services/runtime-config.js` and displayed in the Settings view. There is **no dev-server proxy** — the SPA calls the backend cross-origin directly, which is why the backend's `DevCors` policy exists. Set it for standalone/dev use only; when the SPA is served by the NuGet middleware it must be **unset** so the app uses same-origin URLs (see [Embedding the Dev UI](../guides/embedding-dev-ui.md#troubleshooting)).

### Browser DevTools integration

- **Vue DevTools**: available via the browser extension or the built-in `vite-plugin-vue-devtools` overlay.
- **Debug Panel**: the Playground view includes a collapsible debug panel showing SignalR connection state and streamed message logs — usually faster than the Network tab for chat debugging.
- **SignalR traffic**: inspect the WebSocket to `http://localhost:5158/chathub` in the Network tab (`ReceiveMessageUpdate` frames).

### Linting

```powershell
pnpm lint        # eslint .
pnpm lint:fix    # eslint . --fix
```

## Full-stack development

### Running both services

Open two terminals:

```powershell
# Terminal 1 — backend
dotnet watch --project backend/NetAgentDevUI.Backend.csproj

# Terminal 2 — frontend
Set-Location frontend; pnpm dev
```

Then open <http://localhost:5173>. Start the backend **first** if you want the frontend's initial data loads to succeed without a manual refresh.

### Inter-service communication

| Aspect | Value |
| --- | --- |
| REST base URL | `VITE_API_BASE` → `http://localhost:5158` |
| SignalR hub | `{VITE_API_BASE}/chathub` |
| CORS policy | `DevCors`: allows `http://localhost:5173` and `http://127.0.0.1:5173`, any header/method, **credentials allowed** (required by SignalR) |
| Proxy | none — direct cross-origin calls |

### Common development workflows

- **Add an API endpoint**: controller in `backend/Controllers/`, DTOs in `backend/Models/`, service registration in `backend/Program.cs` (everything is registered as a singleton), then a client function in `frontend/src/services/api.service.js` and store/view wiring.
- **Add a tool executor**: implement `IToolExecutor` in `backend/Services/ToolExecution/`, register it in `Program.cs`; `ToolRouter` picks it up by its `Name`.
- **Add a workflow template**: drop a definition into `backend/samples/workflows/definitions/`, a Mermaid diagram into `diagrams/`, and register it in `catalog.json` — or simply POST it via the Workflows view.
- **Work on the NuGet middleware**: `dotnet build NetAgentDevUI.sln` builds all four .NET projects (CLI, backend, `src/NetAgentDevUI` package, `samples/MinimalMafHost`). The package embeds `frontend/dist/` at build time — build the frontend first or the build warns and the packaged UI route returns 503 guidance. Exercise it live with the sample host: `$env:ASPNETCORE_URLS = "http://localhost:5990"; dotnet run --project samples/MinimalMafHost` (zero config, echo agents), then open `http://localhost:5990/dev-ui`.
- **Before pushing**: run the required local verification — `pnpm lint` + `pnpm build`, then `dotnet build NetAgentDevUI.sln` (see [Run Tests](../guides/run-tests.md)).

## Troubleshooting

| Symptom | Likely cause / fix |
| --- | --- |
| Chat replies with setup guidance instead of answers | `AzureAI:Enabled` is `false` (the stub runtime is active). Follow [02 — Configuration](02-configuration.md). |
| Backend throws `InvalidOperationException` at startup | `AzureAI:Enabled=true` but `Endpoint`, `ApiKey`, or `Model` missing. Set `AZUREAI__APIKEY` etc. |
| Browser console shows CORS errors | Frontend not on port 5173 (or backend moved off 5158 without updating `VITE_API_BASE`). Keep both defaults. |
| `pnpm dev` fails with "port already in use" | `strictPort` is intentional; free port 5173 rather than changing it. |
| Agents/tools you created disappeared | Expected — agent and tool state is in-memory and resets on backend restart. Workflows persist (file-backed). |
| Tools show as disabled in the Tools view | The corresponding API key is missing (`search-bing`, `search-brave`, `knowledge-base` are availability-gated by config presence). |
| `pnpm` not found or wrong version | Run `corepack enable`; the pinned version comes from `frontend/package.json`. |
| SignalR stuck on "reconnecting" | Backend restarted; the client auto-reconnects and re-joins its conversation group. If stuck, reload the page. |

### Logs and diagnostics

- **Backend logs**: written to the console (default levels: `Information`, `Microsoft.AspNetCore=Warning`). Increase verbosity in `appsettings.Development.json` under `Logging:LogLevel`.
- **Frontend logs**: browser console, plus the Playground debug panel for chat/SignalR events.
- **Environment snapshot**: `GET http://localhost:5158/api/settings` returns what the backend actually sees (with secrets masked) — the fastest way to verify configuration loaded correctly.

### Performance profiling

- Backend: `dotnet-trace collect -- dotnet run --project backend/NetAgentDevUI.Backend.csproj`, or attach the VS Code .NET profiler. OpenTelemetry spans (once exported — see [monitoring guide](../guides/setting-up-monitoring.md)) show per-request and outbound HTTP timing.
- Frontend: Vite's built-in `pnpm build` output reports bundle sizes; use the browser Performance tab for runtime profiling.
