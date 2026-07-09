# Commands, Scripts & Tests Reference

Complete reference of all commands used to build, run, verify, and maintain the project. Commands are shown in PowerShell syntax; all run from the repository root unless noted.

## Backend & CLI commands (.NET)

| Command | Description | Usage example |
| --- | --- | --- |
| Restore packages | Restores NuGet dependencies for all projects | `dotnet restore` |
| Build CLI | Builds the quickstart console app | `dotnet build AgentQuickstartCli.csproj -c Release` |
| Build backend | Builds the ASP.NET Core backend | `dotnet build backend/NetAgentDevUI.Backend.csproj -c Release` |
| Run CLI | Runs the echo-agent quickstart with a prompt | `dotnet run --project AgentQuickstartCli.csproj -c Release -- "Write a limerick about agents"` |
| Run backend | Starts the API + SignalR hub on `http://localhost:5158` | `dotnet run --project backend/NetAgentDevUI.Backend.csproj` |
| Run backend (hot reload) | Restarts/patches on file change | `dotnet watch --project backend/NetAgentDevUI.Backend.csproj` |
| Publish backend | Produces a deployable output (includes `samples/`) | `dotnet publish backend/NetAgentDevUI.Backend.csproj -c Release -o publish/backend` |
| Outdated packages | Lists NuGet updates available | `dotnet list backend/NetAgentDevUI.Backend.csproj package --outdated` |
| Vulnerability scan | Lists vulnerable (incl. transitive) packages | `dotnet list backend/NetAgentDevUI.Backend.csproj package --vulnerable --include-transitive` |

> There is no `dotnet test` target yet — no test projects exist. See [Testing reference](#testing-reference).

## Frontend commands (pnpm)

Run from `frontend/`. Activate the pinned pnpm once with `corepack enable`.

| Command | Description | Usage example |
| --- | --- | --- |
| Install dependencies | Installs per `pnpm-lock.yaml` | `pnpm install` |
| Install (strict) | Fails if lockfile is out of date (use for a clean, reproducible install) | `pnpm install --frozen-lockfile` |
| Start dev server | Vite dev server on `http://localhost:5173` (strict port, HMR) | `pnpm dev` |
| Build production | Production bundle → `frontend/dist/` | `pnpm build` |
| Preview build | Serves the production bundle locally | `pnpm preview` |
| Run linting | ESLint over the project | `pnpm lint` |
| Fix lint issues | ESLint with auto-fix | `pnpm lint:fix` |
| Outdated packages | Lists npm updates available | `pnpm outdated` |
| Audit | Scans for vulnerable npm packages | `pnpm audit` |

> There is no `type-check` script — the frontend is JavaScript (no TypeScript) — and no `test` script yet.

## Docker commands

**Not applicable yet** — the project ships no Dockerfile or compose file. See the [Docker Reference](docker-reference.md) for status and a reference recipe.

## Utility scripts

The project defines **no custom shell/utility scripts** (no `scripts/` directory, no npm scripts beyond the table above). Useful ad-hoc commands:

| Task | Command | Notes |
| --- | --- | --- |
| Smoke-test the API | `Invoke-RestMethod http://localhost:5158/api/agents` | Expect the seeded sample agent |
| Inspect effective config | `Invoke-RestMethod http://localhost:5158/api/settings` | Secrets masked |
| Fetch the OpenAPI document | `Invoke-RestMethod http://localhost:5158/openapi/v1.json` | Development environment only |
| Create an agent | `Invoke-RestMethod http://localhost:5158/api/agents -Method Post -ContentType 'application/json' -Body '{"id":"a1","name":"Agent One"}'` | POST is upsert |
| Enable pinned pnpm | `corepack enable` | Once per machine |

> `.vscode/tasks.json` exists locally but is stale (duplicated entries pointing at non-existent project paths) — prefer the commands above. `.vscode/` is gitignored.

## Local verification commands

Run before committing or pushing, in two **sequential** stages — the frontend stage first, because its `dist/` output is embedded by the .NET build:

| Stage | Steps |
| --- | --- |
| Frontend (in `frontend/`) | `pnpm install --frozen-lockfile` → `pnpm lint` → `pnpm build` (produces `dist/`) |
| .NET | `dotnet build NetAgentDevUI.sln -c Release` → `dotnet pack src/NetAgentDevUI/NetAgentDevUI.csproj -c Release` → run `samples/MinimalMafHost` on `:5990` and curl-smoke `/dev-ui` (capabilities JSON, agents JSON, injected `<base href>`) |

Full walkthrough: [Run Tests](../guides/run-tests.md#run-the-verification-checks-locally).

## Testing reference

Current state: **no automated tests**; verification is build + lint + manual smoke tests, documented step-by-step in the [Run Tests guide](../guides/run-tests.md).

| Layer | Today | Target when contributed |
| --- | --- | --- |
| Backend unit tests | — | xUnit project under `backend/tests/`, run via `dotnet test` |
| Frontend unit tests | — | Vitest (`pnpm add -D vitest`, `pnpm test`) |
| Integration/E2E | manual smoke tests | `WebApplicationFactory`-based API tests; Playwright for the SPA |
| Coverage | — | `dotnet test --collect:"XPlat Code Coverage"` / `vitest --coverage` |

**Test environment setup requirements** (for the manual suite): backend running on 5158; frontend on 5173; optionally `AZUREAI__*` set for live-chat scenarios — without them, chat correctly returns stub-runtime guidance, which is itself a testable behavior.
