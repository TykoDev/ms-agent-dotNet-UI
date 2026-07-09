# How to Run Tests and Verification Checks

**Goal:** verify a change is sound before committing or opening a PR, using the required local verification checks plus manual smoke tests.

## Current state of testing

> **Honest status:** the project has **no automated test suites yet** — there is no `backend/tests/` project and no frontend test runner configured. Verification today is *build + lint + manual smoke tests*, run locally before pushing. Adding test projects is a welcome contribution (see [Development Planning](development-planning.md)).

## Run the verification checks locally

The required local verification runs in two sequential stages: **frontend lint + build** (producing `dist/`), then a **.NET stage** that builds the whole solution, packs the NuGet package, and smoke-tests the drop-in sample host (the .NET build embeds `frontend/dist/`, so run the frontend stage first). Run them before committing or pushing:

### 1. Frontend lint + build (first — the .NET build embeds its output)

```powershell
Set-Location frontend
pnpm install --frozen-lockfile   # mirrors a clean install; plain `pnpm install` is fine locally
pnpm lint
pnpm build
Set-Location ..
```

`pnpm lint` runs ESLint (flat config: `@eslint/js` recommended + `eslint-plugin-vue` essential). `pnpm lint:fix` auto-fixes what it can. `pnpm build` produces `frontend/dist/`, which the package build embeds — without it, the `src/NetAgentDevUI` build warns and the packaged UI route returns 503 guidance.

### 2. .NET build + pack

```powershell
dotnet build NetAgentDevUI.sln -c Release           # CLI + backend + package + sample host
dotnet pack src/NetAgentDevUI/NetAgentDevUI.csproj -c Release -o artifacts/packages
```

Both must succeed with zero errors.

### 3. Drop-in smoke test

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5990"
dotnet run --project samples/MinimalMafHost --no-build -c Release
```

Then, in another terminal, verify the host responds as expected:

```powershell
Invoke-RestMethod http://localhost:5990/dev-ui/api/capabilities   # runtimes contains "maf"
Invoke-RestMethod http://localhost:5990/dev-ui/api/agents         # contains the "echo" agent
(Invoke-WebRequest http://localhost:5990/dev-ui/).Content -match '<base href="/dev-ui/">'   # SPA served with injected base href
```

## Manual smoke tests

After the builds pass, exercise the runtime paths your change touches:

### CLI

```powershell
dotnet run --project AgentQuickstartCli.csproj -c Release -- "smoke test"
# Expect: Agent result: Echo: smoke test
```

### Backend API (no UI needed)

Start the backend, then:

```powershell
# Agents list — expect the seeded pirate agent
Invoke-RestMethod http://localhost:5158/api/agents

# Tool catalog — expect built-in tools with correct IsEnabled flags
Invoke-RestMethod http://localhost:5158/api/tools

# Workflow catalog — expect 8 templates
Invoke-RestMethod http://localhost:5158/api/workflows

# Environment snapshot — expect masked secrets, correct counts
Invoke-RestMethod http://localhost:5158/api/settings

# Create an agent (exercises validation + upsert)
Invoke-RestMethod http://localhost:5158/api/agents -Method Post -ContentType 'application/json' `
  -Body '{"id":"smoke","name":"Smoke Test Agent"}'
```

### Full-stack chat (requires Azure configured)

1. Start backend and frontend, open <http://localhost:5173/playground>.
2. Select an agent, send a message, and confirm tokens stream in.
3. Open the debug panel and confirm the delta sequence: `started` → `text`… → `completed` (with `toolCall`/`toolResult` deltas — rendered as collapsible chips in the transcript — if the agent invoked a tool).
4. Click **Stop** mid-stream and confirm the stream cancels.
5. Click **Reset** and confirm a fresh conversation id.

Without Azure configured, the correct behavior is an `error` delta containing setup guidance (from the stub runtime) — that is a pass, not a failure.

### Regression checklist for common change types

| You changed… | Verify |
| --- | --- |
| A controller or model | The affected endpoint via `Invoke-RestMethod` and the OpenAPI doc (`/openapi/v1.json`) still generates |
| Tool execution code | Tools view toggles work; chat with a search-capable agent triggers the tool (needs a search key) |
| Workflow catalog code | `GET /api/workflows`, visualize a template in the UI, create a workflow and confirm files appear in `backend/samples/workflows/` |
| SignalR / chat pipeline | Full-stack chat smoke test above, including Stop and reconnect (restart backend mid-session) |
| Frontend store/view | `pnpm lint` + click through the affected view; check the browser console for errors |

## Dependency health checks (occasional)

```powershell
dotnet list AgentQuickstartCli.csproj package --outdated
dotnet list backend/NetAgentDevUI.Backend.csproj package --outdated
dotnet list backend/NetAgentDevUI.Backend.csproj package --vulnerable --include-transitive

Set-Location frontend
pnpm outdated
pnpm audit
```

> Note: `Microsoft.OpenApi` is intentionally pinned (currently `2.10.0`) in the backend to patch a transitive vulnerability (NU1903) — don't "clean up" that pin without checking the advisory is resolved upstream.

## Adding automated tests (future)

When contributing test infrastructure, the expected layout is:

- **Backend:** an xUnit project under `backend/tests/` (e.g. `NetAgentDevUI.Backend.Tests.csproj`), run with `dotnet test`. Services are constructor-injected singletons with interfaces (`IAgentRegistry`, `IToolCatalog`, …), so they are unit-testable without a host.
- **Frontend:** Vitest is the natural fit for the Vite 8 toolchain (`pnpm add -D vitest`, a `test` script, and specs beside stores/utils — `workflowDiagramRenderer.js` is the highest-value pure-function target).
- **Verification:** add the test commands (`dotnet test`, a frontend `pnpm test`) to the local verification sequence above — and to a CI workflow if one is later introduced.
