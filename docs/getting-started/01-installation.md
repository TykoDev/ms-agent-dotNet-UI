# 01 — Installation

This tutorial takes you from an empty machine to a fully built project. No prior knowledge of the codebase is assumed. By the end you will have the main components — the CLI, the backend API, and the web frontend — built and ready to run. (This is the **standalone dev app** path; to embed the dev UI in your own host instead, see [Embedding the Dev UI](../guides/embedding-dev-ui.md).)

## What you are installing

The repository contains these independently buildable components:

| Component | Technology | Entry point |
| --- | --- | --- |
| **AgentQuickstartCli** | .NET 10 console app | `Program.cs` + `AgentQuickstartCli.csproj` (repo root) |
| **Backend** (NetAgentDevUI.Backend) | ASP.NET Core 10 Web API + SignalR | `backend/NetAgentDevUI.Backend.csproj` |
| **Frontend** | Vue 3 + Vite 8 SPA | `frontend/` (pnpm workspace) |
| **NetAgentDevUI package** | NuGet middleware (net8.0 + net10.0) | `src/NetAgentDevUI/NetAgentDevUI.csproj` |
| **MinimalMafHost sample** | .NET 10 web app (drop-in reference host) | `samples/MinimalMafHost/` |

> **Note:** `NetAgentDevUI.sln` now includes **four projects**: the CLI, the backend, the `src/NetAgentDevUI` package, and the `samples/MinimalMafHost` sample. The frontend is built separately with pnpm. If `frontend/dist/` doesn't exist yet, building the package emits a warning that the SPA won't be embedded — harmless for the standalone path.

## Step 1: Install prerequisites

Install the following, in any order:

1. **.NET SDK 10.x** — <https://dotnet.microsoft.com/download>

   Verify:

   ```powershell
   dotnet --version   # should print 10.0.x
   ```

2. **Node.js** `>=24.18.0` (24 LTS) — <https://nodejs.org>

   Verify:

   ```powershell
   node --version     # e.g. v24.x
   ```

3. **pnpm** — the frontend pins `pnpm@11.10.0` via the `packageManager` field in `frontend/package.json`. The easiest way to get exactly that version is Corepack, which ships with Node:

   ```powershell
   corepack enable
   ```

4. **Git** — <https://git-scm.com>

## Step 2: Clone the repository

```powershell
git clone <repository-url>
Set-Location <repository-folder>
```

All commands below run from the repository root unless stated otherwise.

## Step 3: Restore and build the .NET projects

```powershell
# Restore NuGet packages
dotnet restore

# Build the CLI
dotnet build AgentQuickstartCli.csproj --configuration Release

# Build the backend
dotnet build backend/NetAgentDevUI.Backend.csproj --configuration Release
```

Both builds should finish with `0 Warning(s), 0 Error(s)`.

> **Alternative:** `dotnet build NetAgentDevUI.sln` builds all four .NET projects (CLI, backend, package, sample host) in one go. Build the frontend first (Step 4) if you want the SPA embedded into the package without a warning.

## Step 4: Install and build the frontend

```powershell
Set-Location frontend
pnpm install
pnpm build
Set-Location ..
```

`pnpm install` respects the lockfile (`pnpm-lock.yaml`); `pnpm build` produces a production bundle in `frontend/dist/` (gitignored).

## Step 5: Smoke-test each component

**CLI** — runs entirely offline (it is a local echo agent; no keys needed):

```powershell
dotnet run --project AgentQuickstartCli.csproj --configuration Release -- "Hello agents"
# → Agent result: Echo: Hello agents
```

**Backend** — starts on `http://localhost:5158`:

```powershell
dotnet run --project backend/NetAgentDevUI.Backend.csproj
```

In another terminal, verify it responds:

```powershell
Invoke-RestMethod http://localhost:5158/api/agents
# → returns the seeded "Jack Sparrow" sample agent
```

**Frontend** — starts the Vite dev server on `http://localhost:5173`:

```powershell
Set-Location frontend
pnpm dev
```

Open <http://localhost:5173> in a browser. You should see the NetAgentDevUI shell with the Playground, Workflows, Agents, Tools, and Settings views.

> **Chat won't answer yet.** Out of the box, `AzureAI:Enabled` is `false`, so the chat playground returns setup guidance instead of model responses. That is expected — the next tutorial enables it.

## Where to next

→ Continue with [02 — Configuration](02-configuration.md) to connect Azure AI and enable live chat.
