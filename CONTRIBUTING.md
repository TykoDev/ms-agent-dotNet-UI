# Contributing to NetAgentDevUI

Thank you for your interest in improving this project! 🎉 Whether you're fixing a typo, reporting a bug, or building a new feature, contributions of every size are welcome. This project is a development UI for the [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) (`Microsoft.Agents.AI`) with three deliverables:

1. **The standalone dev app** — an ASP.NET Core backend (`backend/`) plus a Vite/Vue 3 frontend (`frontend/`) with the full feature set (agents, tools, workflows, executors, settings).
2. **The `NetAgentDevUI` NuGet middleware package** (`src/NetAgentDevUI/`) — a drop-in dev UI for any ASP.NET Core host running Microsoft Agent Framework, with the built SPA embedded in the assembly.
3. **A sample host + CLI quickstart** — `samples/MinimalMafHost/` (the two-line drop-in reference host, also the local smoke-test host) and `AgentQuickstartCli.csproj` (a minimal console quickstart).

By participating you agree to our [Code of Conduct](CONDUCT.md).

## How you can contribute

- **Report bugs** — open an issue using the [bug report template](.github/ISSUE_TEMPLATE/bug_report.md) with clear reproduction steps, expected vs. actual behavior, and your environment.
- **Suggest features** — use the [feature request template](.github/ISSUE_TEMPLATE/feature_request.md); the [development planning guidelines](docs/guides/development-planning.md) explain how requests are evaluated.
- **Write code** — bug fixes, new tool executors, workflow templates, UI improvements, package ergonomics. Test infrastructure (xUnit/Vitest) is an especially welcome contribution.
- **Improve documentation** — the `docs/` folder follows the [Diátaxis](https://diataxis.fr/) model; corrections and additions are always valuable.
- **Triage** — reproducing reported bugs and refining issues helps enormously.

## Development setup

Full walkthrough: [docs/getting-started/](docs/getting-started/01-installation.md). The short version:

### 1. Clone and install prerequisites

- .NET SDK 10.x
- Node.js `>=24.18.0` (24 LTS)
- pnpm via `corepack enable` (version pinned in `frontend/package.json`)

```powershell
git clone <repository-url>
Set-Location <repository-folder>
```

### 2. Install all dependencies

```powershell
dotnet restore
Set-Location frontend
corepack enable
pnpm install
Set-Location ..
```

### 3. Set up environment variables

The standalone backend runs out-of-the-box with **no configuration** (chat returns setup guidance until Azure is enabled), and the sample host needs **nothing at all**. To enable live chat in the standalone app:

```powershell
Copy-Item backend/appsettings.Development.Example.json backend/appsettings.Development.json
Copy-Item frontend/.env.example frontend/.env.development
# Edit appsettings.Development.json: AzureAI.Enabled=true, Endpoint, Model
$env:AZUREAI__APIKEY = "<your-key>"
```

See the [configuration tutorial](docs/getting-started/02-configuration.md) and [environment variables reference](docs/reference/environment-variables.md).

### 4. Build the project

**Build the frontend first** — the `NetAgentDevUI` package embeds `frontend/dist` into the assembly at build/pack time. If `dist` is missing, the package still builds (with a warning) but the UI route serves setup guidance instead of the SPA.

```powershell
Set-Location frontend; pnpm build; Set-Location ..
dotnet build NetAgentDevUI.sln -c Release
```

The solution contains four projects: `AgentQuickstartCli`, `NetAgentDevUI.Backend`, `NetAgentDevUI` (the package), and `MinimalMafHost` (the sample).

### 5. Run the verification suite

There are no automated test projects yet — the required checks are the local verification steps below, plus manual smoke tests. Run them before committing:

```powershell
# 1. Frontend lint + build
Set-Location frontend; pnpm lint; pnpm build; Set-Location ..

# 2. Solution build + package pack
dotnet build NetAgentDevUI.sln -c Release
dotnet pack src/NetAgentDevUI/NetAgentDevUI.csproj -c Release -o artifacts/packages

# 3. Drop-in smoke test
$env:ASPNETCORE_URLS = "http://localhost:5990"
dotnet run --project samples/MinimalMafHost --no-build -c Release
# In another terminal, verify the drop-in host responds:
curl http://localhost:5990/dev-ui/api/capabilities   # expect JSON with "runtimes":["maf"]
curl http://localhost:5990/dev-ui/api/agents          # expect an agent with "id":"echo"
curl http://localhost:5990/dev-ui/                    # expect injected <base href="/dev-ui/">
```

Manual smoke-test checklist: [docs/guides/run-tests.md](docs/guides/run-tests.md).

### 6. Run it

**Standalone dev app** (full feature set):

```powershell
# Terminal 1
dotnet run --project backend/NetAgentDevUI.Backend.csproj   # http://localhost:5158
# Terminal 2
Set-Location frontend; pnpm dev                             # http://localhost:5173
```

**Drop-in sample host** (the NuGet package story, zero config):

```powershell
dotnet run --project samples/MinimalMafHost                 # then open /dev-ui
```

## Submission guidelines

### Branching strategy

Branch from `main`:

| Prefix | Use |
| --- | --- |
| `feature/<short-name>` | New functionality |
| `bugfix/<short-name>` | Bug fixes |
| `docs/<short-name>` | Documentation-only changes |
| `chore/<short-name>` | Tooling, dependencies, config |

### Commit message format

Use [Conventional Commits](https://www.conventionalcommits.org/):

```
feat(backend): add rate limiting to chat endpoint
feat(package): expose conversation idle timeout option
fix(frontend): rejoin SignalR group after reconnect
docs: document executor parallel mode
chore(deps): bump vite to 8.2
```

### Pull request process

1. Keep PRs focused — **one logical change per PR**.
2. Run the required local verification first. It runs:
   - `pnpm lint` + `pnpm build` in `frontend/` (the dist bundle becomes the embedded SPA);
   - `dotnet build NetAgentDevUI.sln -c Release`;
   - `dotnet pack src/NetAgentDevUI` with the SPA embedded;
   - runs `samples/MinimalMafHost` and curl-checks `/dev-ui/api/capabilities`, `/dev-ui/api/agents`, and the injected `<base href>`.
3. Fill out the [PR template](.github/PULL_REQUEST_TEMPLATE.md), including the manual smoke tests you ran.
4. Link the related issue (`Closes #123`).
5. Update documentation (`docs/reference/*` for endpoint/config/dependency changes) and add a `CHANGELOG.md` entry under `[Unreleased]`.
6. A code owner (see `.github/CODEOWNERS`) reviews and merges.

### Coding standards

- `.editorconfig` is authoritative: C# = 4-space indent, Allman braces, `System` usings first; JS/Vue/JSON/YAML = 2-space indent; LF line endings.
- Frontend: ESLint flat config (`pnpm lint` / `pnpm lint:fix`); no Prettier — formatting follows the editor + `.editorconfig`.
- Follow the existing patterns (records for DTOs, interface-based singleton services, Pinia stores owning server state) — canonical examples in [AGENTS.md](AGENTS.md) §4.
- **Never commit secrets.** API keys belong in environment variables or gitignored local settings files. See [SECURITY.md](SECURITY.md).

### Package-specific guidance (`src/NetAgentDevUI/`)

- Changes to the **public API** (`AddAgentDevUI`, `MapAgentDevUI`, `AgentDevUIOptions`, `IDevUIAgentSource`, and anything else `public`) need XML doc comments — `GenerateDocumentationFile` is on, and this surface is what consumers see in IntelliSense.
- The package targets **net8.0 and net10.0** and depends only on `Microsoft.Agents.AI.Abstractions` + the ASP.NET Core framework reference — don't add dependencies casually.
- **Wire-protocol or capability-contract changes** (SignalR delta types, `/api/capabilities` shape, REST payloads) must update the SPA in the same PR **and** account for both capability variants: the full standalone backend (everything enabled) and the package's core-only surface (chat + read-only agents; `agentEditing`/`tools`/`workflows`/`executors`/`settings` all false). The frontend must degrade gracefully in both.
- Remember the build ordering: the frontend must be built **before** the package is packed, because `dist` is embedded. Always `pnpm build` before `dotnet pack`.

## Questions?

Open a discussion or an issue — happy to help you get started. 🚀
