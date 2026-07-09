# Package Dependencies Reference

Complete reference of all package dependencies. This is a .NET + Node.js project (there is no Python).

## Backend dependencies (NuGet) — `backend/NetAgentDevUI.Backend.csproj`

Target framework: `net10.0` (SDK `Microsoft.NET.Sdk.Web`).

### Core dependencies

| Package | Version | Purpose | Documentation |
| --- | --- | --- | --- |
| Microsoft.Agents.AI | 1.13.0 | Microsoft Agent Framework — `ChatClientAgent`, `AgentSession`, and the native function-calling loop the `MafAgentRuntime` is built on | <https://github.com/microsoft/agent-framework> |
| Microsoft.Extensions.AI | 10.7.0 | `IChatClient` abstraction the chat pipeline is built on | <https://learn.microsoft.com/dotnet/ai/> |
| Microsoft.Extensions.AI.OpenAI | 10.7.0 | OpenAI/Azure OpenAI adapter for `IChatClient` | <https://learn.microsoft.com/dotnet/ai/> |
| Microsoft.Extensions.AI.AzureAIInference | 10.0.0-preview.1.25559.3 | Azure AI Foundry / model-inference adapter | <https://learn.microsoft.com/dotnet/ai/> |
| Azure.AI.OpenAI | 2.1.0 | `AzureOpenAIClient` for `*.openai.azure.com` endpoints | <https://learn.microsoft.com/dotnet/api/overview/azure/ai.openai-readme> |
| Azure.AI.Inference | 1.0.0-beta.5 | `ChatCompletionsClient` for Foundry `/models` endpoints | <https://learn.microsoft.com/dotnet/api/overview/azure/ai.inference-readme> |
| Microsoft.AspNetCore.OpenApi | 10.0.9 | OpenAPI document generation (`MapOpenApi`) | <https://learn.microsoft.com/aspnet/core/fundamentals/openapi> |
| Microsoft.OpenApi | 2.10.0 | **Pinned** to patch a transitive vulnerability (NU1903 / GHSA-v5pm-xwqc-g5wc) pulled in by AspNetCore.OpenApi | <https://github.com/microsoft/OpenAPI.NET> |

### Observability dependencies

| Package | Version | Purpose | Documentation |
| --- | --- | --- | --- |
| OpenTelemetry.Extensions.Hosting | 1.16.0 | OTel host integration | <https://opentelemetry.io/docs/languages/dotnet/> |
| OpenTelemetry.Instrumentation.AspNetCore | 1.16.0 | Inbound HTTP/SignalR spans | <https://opentelemetry.io/docs/languages/dotnet/> |
| OpenTelemetry.Instrumentation.Http | 1.16.0 | Outbound `HttpClient` spans | <https://opentelemetry.io/docs/languages/dotnet/> |

SignalR and CORS come from the ASP.NET Core shared framework (no extra packages).

## Middleware package dependencies (NuGet) — `src/NetAgentDevUI/NetAgentDevUI.csproj`

Target frameworks: **`net8.0` + `net10.0`** (multi-targeted so existing net8 hosts can adopt it).

| Package | Version | Purpose | Documentation |
| --- | --- | --- | --- |
| Microsoft.Agents.AI.Abstractions | 1.13.0 | `AIAgent` abstractions only — hosts bring their own concrete Microsoft Agent Framework implementations | <https://github.com/microsoft/agent-framework> |

Everything else (SignalR, routing, `IMemoryCache`) comes from the `Microsoft.AspNetCore.App` framework reference. The built SPA (`frontend/dist/`) is embedded into the assembly at build/pack time when present; a build warning is emitted otherwise.

## CLI dependencies (NuGet) — `AgentQuickstartCli.csproj`

Target framework: `net10.0` (console).

| Package | Version | Purpose | Documentation |
| --- | --- | --- | --- |
| Microsoft.Agents.AI | 1.13.0 | The Microsoft Agents Framework SDK the CLI exists to exercise | <https://github.com/microsoft/agent-framework> |
| Azure.AI.Projects | 2.0.1 | Azure AI Foundry project client (referenced for upcoming scenarios; current code doesn't call it) | <https://learn.microsoft.com/dotnet/api/overview/azure/ai.projects-readme> |
| Azure.Identity | 1.21.0 | Azure credential chain (referenced for upcoming scenarios) | <https://learn.microsoft.com/dotnet/api/overview/azure/identity-readme> |

## Frontend dependencies (Node.js) — `frontend/package.json`

Engines: Node `>=24.18.0` (24 LTS); package manager pinned to `pnpm@11.10.0`.

### Runtime dependencies

| Package | Version | Purpose | Documentation |
| --- | --- | --- | --- |
| vue | ^3.5.39 | UI framework (Composition API SPA) | <https://vuejs.org> |
| vue-router | ^5.1.0 | Client-side routing (5 lazy-loaded views) | <https://router.vuejs.org> |
| pinia | ^3.0.4 | State management (chat/agents/tools/workflows stores) | <https://pinia.vuejs.org> |
| @microsoft/signalr | ^10.0.0 | Realtime chat streaming client (`/chathub`) | <https://learn.microsoft.com/aspnet/core/signalr/> |
| feather-icons | ^4.29.2 | Icon set for the navigation shell | <https://feathericons.com> |

### Development dependencies

| Package | Version | Purpose | Documentation |
| --- | --- | --- | --- |
| vite | ^8.1.4 | Build tool + dev server (HMR, port 5173) | <https://vitejs.dev> |
| @vitejs/plugin-vue | ^6.0.7 | Vue SFC support in Vite | <https://github.com/vitejs/vite-plugin-vue> |
| vite-plugin-vue-devtools | ^8.1.5 | In-browser Vue DevTools overlay | <https://devtools.vuejs.org> |
| tailwindcss | ^4.3.2 | Utility-first CSS | <https://tailwindcss.com> |
| @tailwindcss/vite | ^4.3.2 | Tailwind 4 Vite integration | <https://tailwindcss.com/docs> |
| @fontsource/inter | ^5.2.8 | Self-hosted Inter font (400/600) | <https://fontsource.org> |
| eslint | ^10.6.0 | Linting (flat config) | <https://eslint.org> |
| @eslint/js | ^10.0.1 | ESLint recommended JS rules | <https://eslint.org> |
| eslint-plugin-vue | ^10.9.2 | Vue lint rules (`flat/essential`) | <https://eslint.vuejs.org> |
| globals | ^17.7.0 | Browser globals for ESLint | <https://github.com/sindresorhus/globals> |

## Version compatibility matrix

| Component | Minimum | Verified against | Notes |
| --- | --- | --- | --- |
| .NET SDK | 10.0 | 10.0.x | CLI, backend, and sample host target `net10.0`; the `NetAgentDevUI` package multi-targets `net8.0` + `net10.0` |
| Node.js | 24.18.0 (24 LTS) | 24 | Enforced via `engines` |
| pnpm | 11.10.0 (pinned) | 11.10.0 | `packageManager` field; use Corepack |
| Vite | 8.x | 8.1.x | Requires Node ≥ 20.19 |
| Tailwind CSS | 4.x | 4.3.x | Uses the Vite plugin, no PostCSS config |

**Known constraints:**

- `Microsoft.Extensions.AI.AzureAIInference` is a **preview** package and `Azure.AI.Inference` is **beta** — expect breaking changes on update; update them together.
- `Microsoft.OpenApi` must stay ≥ 2.7.5 until the transitive advisory is fixed upstream in `Microsoft.AspNetCore.OpenApi`.
- Keep `Microsoft.Agents.AI` (backend, CLI) and `Microsoft.Agents.AI.Abstractions` (middleware package) on the **same version** (currently 1.13.0).
- Frontend must stay on port **5173** (backend CORS is bound to it; Vite `strictPort: true` enforces this).

## Dependency update guidelines

1. **Check what's stale:**

   ```powershell
   dotnet list AgentQuickstartCli.csproj package --outdated
   dotnet list backend/NetAgentDevUI.Backend.csproj package --outdated
   dotnet list src/NetAgentDevUI/NetAgentDevUI.csproj package --outdated
   Set-Location frontend; pnpm outdated
   ```

2. **Update conservatively** — one ecosystem per PR; for the AI packages (`Microsoft.Extensions.AI*`, `Azure.AI.*`, `Microsoft.Agents.AI`) read release notes first, they move fast.
3. **Verify after updating:** both `dotnet build` commands, `pnpm lint`, `pnpm build`, plus the smoke tests in [Run Tests](../guides/run-tests.md) — especially a full-stack chat if AI/SignalR packages changed.
4. **Security scanning:**

   ```powershell
   dotnet list backend/NetAgentDevUI.Backend.csproj package --vulnerable --include-transitive
   Set-Location frontend; pnpm audit
   ```

5. Commit the lockfile (`pnpm-lock.yaml`) with any frontend dependency change; the local verification installs with `--frozen-lockfile`, which fails if the lockfile is out of date.
