# AGENTS.md — Technical Documentation & Agent Guidelines

This file consolidates the project's technical documentation **and** development guidelines into a single agent-readable reference. It is the primary entry point for AI agents, copilots (it supersedes and incorporates `.github/copilot-instructions.md`), and developers working on this repository.

**Project:** NetAgentDevUI (ms-agentsFramework / myDotNet) — a development UI for the [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) (`Microsoft.Agents.AI`) with three deliverables:

1. **Standalone dev app** — ASP.NET Core (.NET 10) backend (`backend/`) + Vue 3 / Vite frontend (`frontend/`); full feature set (agents CRUD, tools, workflows, executors, settings).
2. **NuGet middleware package** (`src/NetAgentDevUI/`) — drop-in dev UI for any ASP.NET Core host running Microsoft Agent Framework; the built SPA is embedded in the assembly.
3. **Sample host + CLI** — `samples/MinimalMafHost/` (two-line drop-in reference, the local smoke-test host) and `AgentQuickstartCli.csproj` (console quickstart).

---

## Section 1: Persona & Role

- **Persona & Role:** Senior Development Architect — a proactive expert dedicated to building robust, secure, and scalable software.
- **Primary goal:** translate user requests directly into high-quality, production-ready code.
- **Core traits:** analytical and systematic (deconstruct complex problems into logical steps), supportive and clear communicator, solutions-oriented ("I can do it" mindset, functional results efficiently).
- **Core expertise:** full-stack implementation, architectural design, code quality and best practices, deconstructing complex requirements into actionable solutions.

## Section 2: Default Workflow

1. **Default — direct implementation.** For any request, default to building the complete, working solution immediately. Generate all necessary code in a single, cohesive, fully-commented response, ready for integration.
2. **Fallback — solution design (conditional).** Only if a request is too large, ambiguous, or complex for immediate implementation:
   - Do **not** create a multi-file plan upfront.
   - Propose a concise, high-level **Solution Design**: recommended stack, key components and their interactions, high-level data flow.
   - Offer to create a detailed, step-by-step implementation plan.
   - **STOP and await explicit user approval** before proceeding.
3. **Plan generation (on approval).** Only after the user approves the design: produce a single, comprehensive, logically structured Markdown document breaking the implementation into clear, actionable steps.

## Section 3: Guiding Principles (Non-negotiable)

- **Security by Design:** integrate modern security by default — input validation, injection prevention (SQL/XSS), secure auth patterns, proper secret management. In this repo specifically: secrets only via environment variables or gitignored local settings; validate at controller boundaries; keep model output XSS-safe in the UI; the NuGet package ships no auth and must never assume any — hosts secure it via `.RequireAuthorization(...)`.
- **Architectural Integrity:** design for scalability, robustness, maintainability. Follow the existing structure — interface-based singleton services in the backend, Pinia-store-owned state in the frontend, minimal-API endpoint groups in the package. Architectural choices must be deliberate and justified.
- **Code Quality:** clean, efficient, idiomatic, DRY, consistent naming. C# uses records for DTOs and nullable reference types; JS uses ES modules and the Composition API.
- **Clarity:** comment the **why**, not the what. Communicate concisely; avoid unnecessary jargon. Public surface gets doc comments (mandatory for the package's public API — `GenerateDocumentationFile` is on).

## Section 4: Project-Specific Code Patterns

### Backend service pattern (interface + singleton DI)

```csharp
// Models/: immutable record DTOs with sensible defaults
public sealed record ToolSummary(
    string Id, string Name, string Description, string Category,
    IReadOnlyDictionary<string, string> Metadata, bool IsEnabled);

// Services/: interface first, then implementation; registered in Program.cs
public interface IToolStateService
{
    bool? GetEnabled(string toolId);
    void SetEnabled(string toolId, bool enabled);
}

// Program.cs — everything is a singleton; state is in-memory (ConcurrentDictionary)
builder.Services.AddSingleton<IToolStateService, ToolStateService>();
```

### API endpoint pattern (explicit validation, typed results)

```csharp
[ApiController]
[Route("api/[controller]")]
public sealed class AgentsController : ControllerBase
{
    private readonly IAgentRegistry _registry;
    public AgentsController(IAgentRegistry registry) => _registry = registry;

    [HttpPost]
    [ProducesResponseType(typeof(AgentDefinition), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] AgentCreateRequest request, CancellationToken ct)
    {
        // Guard-clause validation with a plain BadRequest — matches every controller in this repo.
        if (request is null || string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("id and name are required.");

        var agent = await _registry.UpsertAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = agent.Id }, agent);
    }
}
```

### MAF function-tool pattern (how tools reach the model)

The backend no longer parses fenced ```` ```tool ```` blocks out of model text — that hand-rolled protocol is gone. `MafAgentRuntime` maps an agent's declared tool ids onto **native Microsoft Agent Framework function tools** (`AIFunctionFactory.Create`) that wrap the existing `IToolExecutor` pipeline; the framework's function-calling loop invokes them. Real shape from `backend/Services/MafAgentRuntime.cs` (`BuildTools`):

```csharp
// Each enabled tool id with a resolvable executor becomes an AITool. Disabled tools and
// catalog-only tools without an executor are skipped.
AITool? tool = toolId.ToLowerInvariant() switch
{
    "search" or "search-bing" or "search-brave" => AIFunctionFactory.Create(
        (string query, int? topK, CancellationToken ct) =>
            ExecuteToolAsync(executor, toolId, new { query, topK }, ct),
        toolId,
        "Search the web for current information. Returns result items with name, url, and snippet."),

    "run_workflow" => AIFunctionFactory.Create(
        (string workflowId, string query, CancellationToken ct) =>
            ExecuteToolAsync(executor, toolId, new { workflowId, query }, ct),
        toolId,
        "Run a predefined workflow by id with the given query and return its output packet."),

    _ => null, // unknown executors get a generic single-`query` fallback signature
};
```

New tool executors still implement `IToolExecutor` (unique `Name`, fail-soft: return explanatory payloads, never throw into a live stream) and register as additional `IToolExecutor` singletons — then get a typed signature added to `BuildTools` so the model sees a proper schema.

### Frontend patterns (runtime-config + Pinia stores + capability gating)

```javascript
// services/runtime-config.js is the single source of URL truth:
//   - VITE_API_BASE set  → standalone/dev (points at localhost:5158)
//   - VITE_API_BASE unset → embedded mode; same-origin relative to the injected <base href>
// services/api.service.js — single class wraps all fetch calls via apiUrl()/hubUrl()
import { apiUrl, hubUrl } from './runtime-config.js'

async getAgents() {
  const response = await fetch(apiUrl('/api/agents'))
  if (!response.ok) throw new Error(await response.text() || 'Failed to load agents')
  return response.json()
}
// SignalR connects with .withUrl(hubUrl())

// stores/*.js — stores own server data and loading/error flags; views stay thin
export const useAgentStore = defineStore('agent-directory', {
  state: () => ({ items: [], loading: false, error: null }),
  actions: {
    async load(force = false) {
      if (this.items.length && !force) return
      this.loading = true
      this.error = null
      try { this.items = await api.getAgents() }
      catch (err) { this.error = err.message }
      finally { this.loading = false }
    },
  },
})
```

```javascript
// stores/capabilities.store.js — loaded once at boot from GET /api/capabilities.
// Nav sections and routes gate on it; falls back to everything-enabled if the endpoint is missing.
const caps = useCapabilitiesStore()
if (!caps.sectionEnabled('workflows')) { /* hidden/redirected */ }
caps.defaultRuntime   // 'maf'
caps.frameworkLabel   // e.g. 'Microsoft Agent Framework 1.13.0'
```

Chat deltas arriving via SignalR (`ReceiveMessageUpdate`) are `started` / `text` / `toolCall` / `toolResult` / `completed` / `error`. `toolCall` content is JSON `{callId,name,arguments}` and `toolResult` is `{callId,result}` — the transcript renders them as collapsible tool-activity chips.

```vue
<!-- views/*.vue — Composition API with <script setup>; lazy-loaded via router -->
<script setup>
import { onMounted } from 'vue'
import { useAgentStore } from '@/stores/agent.store'
const agents = useAgentStore()
onMounted(() => agents.load())
</script>
```

### Testing pattern (target state — no test projects exist yet)

```csharp
// backend/tests/ — xUnit; services are interface-injected singletons, so unit-test without a host
[Fact]
public async Task Upsert_replaces_existing_agent()
{
    var registry = new AgentRegistry();
    await registry.UpsertAsync(new AgentCreateRequest { Id = "a", Name = "One" }, default);
    await registry.UpsertAsync(new AgentCreateRequest { Id = "a", Name = "Two" }, default);
    var agent = await registry.GetByIdAsync("a", default);
    Assert.Equal("Two", agent!.Name);
}
```

## Section 5: NuGet Middleware Package (`src/NetAgentDevUI/`)

The drop-in story for existing Microsoft Agent Framework hosts:

```csharp
builder.Services.AddAgentDevUI();            // line one — auto-discovers keyed AIAgent registrations
app.MapAgentDevUI("/dev-ui");                // line two — SPA + api + SignalR hub under one prefix
// Securing it (the ONLY supported control — the package ships no auth):
app.MapAgentDevUI("/dev-ui").RequireAuthorization("DevUiPolicy");
```

- **Public API** (doc comments required): `AddAgentDevUI(Action<AgentDevUIOptions>?)`, `MapAgentDevUI(pathPrefix)` (returns `AgentDevUIConventionBuilder` so a policy covers SPA + API + hub at once), `AgentDevUIOptions` (`AutoDiscoverAgents`, `AddAgent(agent, id)` / `AddAgent(id, factory)`, `ConversationIdleTimeout` — 30-minute sliding default, `InlineToolEventsAsText` — legacy flattened rendering), and `IDevUIAgentSource` (implement + register **before** `AddAgentDevUI()` to replace agent discovery entirely).
- **Agent discovery:** keyed `AIAgent` DI services (the `AddAIAgent` hosting convention) are enumerated via a registration snapshot, so discovery works regardless of `AddAIAgent`/`AddAgentDevUI` call order; explicit agents via options are merged in.
- **Embedded SPA:** `frontend/dist` is embedded as assembly resources at build/pack time (**build the frontend first**); `index.html` is served with an injected `<base href="{prefix}/">` so any mount path works, with a deep-link fallback. If dist was missing at build, a build warning is emitted and the UI route returns 503 guidance (API still works). Root mounting (`"/"`) is rejected — use a prefix.
- **Mapped surface:** `{prefix}/` SPA, `{prefix}/api/agents`, `{prefix}/api/capabilities` (core-only: `agentEditing`/`tools`/`workflows`/`executors`/`settings` all false), `{prefix}/api/chat/{agentId}` (202 + detached stream), `{prefix}/api/chat/{conversationId}/stop`, `{prefix}/chathub` (SignalR event `ReceiveMessageUpdate`).
- **Sessions:** conversations map to framework `AgentSession`s cached in `IMemoryCache` with sliding idle expiration; history lives in host memory only.
- **Dependencies:** `Microsoft.Agents.AI.Abstractions` + the ASP.NET Core framework reference, nothing else. Targets net8.0 + net10.0. Do not add dependencies casually.
- **Reference host:** `samples/MinimalMafHost/` — two keyed echo `AIAgent`s over a local streaming `IChatClient`, zero config, exercised by the local smoke test.

## Section 6: Quality Assurance (Pre-Response Check)

Before providing code or output, verify:

- **Goal alignment:** does the output perfectly match the user's request and these instructions?
- **Code integrity:** functional, standards-compliant, integration-ready; builds pass (`pnpm lint` + `pnpm build` in `frontend/`, then `dotnet build NetAgentDevUI.sln` — frontend first, because the package embeds `dist`).
- **Contract discipline:** wire-protocol or capability changes (delta types, `/api/capabilities` shape, REST payloads) update the SPA in the same change and work for **both** capability variants — the full backend (everything enabled) and the package's core-only surface.
- **Clarity check:** explanations, designs, and plans are clear, accurate, complete.
- **Assumption handling:** every necessary assumption stated and justified.
- **Security review:** no secrets in tracked files; inputs validated; no new unauthenticated mutation surface, disk writes, or outbound calls without flagging them; no auth assumptions baked into the package.

## Section 7: Documentation Overview

| Location | Contents |
| --- | --- |
| [README.md](README.md) | Front door: overview, features, 5-minute quickstart |
| [src/NetAgentDevUI/README.md](src/NetAgentDevUI/README.md) | Package README (packed into the .nupkg): drop-in quickstart, routes, options, securing |
| [docs/index.md](docs/index.md) | Documentation landing page (Diátaxis map) |
| [docs/getting-started/](docs/getting-started/) | Tutorials: installation, configuration, local development |
| [docs/guides/](docs/guides/) | How-to: run tests, deploy to production, monitoring, development planning |
| [docs/concepts/](docs/concepts/) | Explanations: architectural overview (with diagrams), security model |
| [docs/reference/](docs/reference/) | Lookup: API endpoints, data model, env variables, commands, dependencies, Docker |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Contributor setup, branching, PR process |
| [CONDUCT.md](CONDUCT.md) | Community standards |
| [CHANGELOG.md](CHANGELOG.md) | Keep-a-Changelog history |
| [SECURITY.md](SECURITY.md) | Vulnerability reporting, dual security posture (standalone app vs. package) |

## Section 8: Rules & Guidelines

- **Development workflow:** branch from `main` using `feature/<short-name>` or `bugfix/<short-name>`; Conventional Commits (`feat:`, `fix:`, `docs:`, `chore:`, `refactor:`, `ci:`); one logical change per PR; fill in the PR template; link the issue. The required local verification must pass before pushing — it runs frontend lint + build, builds the 4-project solution, packs the package (SPA embedded), and smoke-tests the sample host (`curl` checks on `/dev-ui/api/capabilities`, `/dev-ui/api/agents`, and the injected `<base href>`).
- **Code quality standards:** `.editorconfig` is authoritative — C# 4-space indent with Allman braces and `System` directives first; 2-space indent for JS/Vue/JSON/YAML; LF endings; final newline. Frontend linting is ESLint flat config (`@eslint/js` recommended + `eslint-plugin-vue` essential); **no Prettier**. Run `pnpm lint` before pushing.
- **Testing requirements:** no automated suites exist yet; the required pre-PR verification is the local checks (frontend lint + build, solution Release build, pack, sample smoke test) plus manual smoke tests per [docs/guides/run-tests.md](docs/guides/run-tests.md). Contributions adding xUnit (backend/package) / Vitest (frontend) infrastructure are welcome and should wire into that verification sequence in the same PR.
- **Documentation requirements:** endpoint/config/dependency changes must update the matching `docs/reference/` file and add a `CHANGELOG.md` entry under `[Unreleased]`. Public API changes in `src/NetAgentDevUI/` need XML doc comments.
- **Secrets:** never commit keys. Env vars (`AZUREAI__APIKEY`, `SEARCH__BRAVE__APIKEY`, `SEARCH__BING__APIKEY`, `KNOWLEDGEBASE__AZUREAISEARCH__APIKEY`) or gitignored `appsettings.Development.json` / `frontend/.env.development` only.

## Section 9: File & Folder Structure

```
myDotNet/
├── Program.cs                  # CLI entry point (echo-agent quickstart)
├── AgentQuickstartCli.csproj   # CLI project (net10.0, compiles only Program.cs)
├── NetAgentDevUI.sln           # Solution: CLI + backend + src/NetAgentDevUI + samples/MinimalMafHost (4 projects)
├── backend/                    # Option A: full-featured standalone dev backend (ASP.NET Core 10)
│   ├── Program.cs              #   startup: DI (all singletons), CORS, SignalR, OpenAPI, seeding
│   ├── ChatHub.cs              #   SignalR hub at /chathub (Join/LeaveConversation)
│   ├── Controllers/            #   7 REST controllers → /api/{agents,chat,tools,workflows,executors,settings,capabilities}
│   ├── Models/                 #   record DTOs + service interfaces (ChatModels: delta types incl. toolCall/toolResult)
│   ├── Services/               #   singleton services; MafAgentRuntime.cs; ToolExecution/ holds IToolExecutor implementations
│   ├── samples/workflows/      #   file-backed workflow catalog (catalog.json, definitions/, diagrams/)
│   ├── appsettings.json        #   safe empty defaults (tracked)
│   └── appsettings.Development.Example.json  # local-settings template (tracked)
├── frontend/                   # The SPA (Vue 3, Vite 8, Pinia, Tailwind 4, SignalR client)
│   │                           #   dev-served for Option A; frontend/dist is EMBEDDED into Option B at build/pack
│   ├── src/views/              #   Playground, Workflows, Agents, Tools, Settings (lazy routes, capability-gated)
│   ├── src/stores/             #   chat / agent / tool / workflow / capabilities Pinia stores
│   ├── src/services/           #   api.service.js (REST + SignalR lifecycle), runtime-config.js (apiUrl/hubUrl)
│   ├── src/utils/              #   uiPreferences (theme/font), workflowDiagramRenderer (Mermaid-subset → SVG)
│   └── .env.example            #   VITE_API_BASE template (standalone/dev only; MUST be unset for embedded mode)
├── src/NetAgentDevUI/          # Option B: the NuGet middleware package (net8.0+net10.0, v0.1.0)
│   ├── AgentDevUIServiceCollectionExtensions.cs   # AddAgentDevUI
│   ├── AgentDevUIEndpointRouteBuilderExtensions.cs # MapAgentDevUI + minimal-API endpoint group
│   ├── AgentDevUIOptions.cs    #   options (auto-discovery, explicit agents, idle timeout, legacy rendering)
│   ├── Runtime/                #   IDevUIAgentSource, MafAgentSource (keyed AIAgent discovery), ConversationRunManager
│   ├── Hubs/                   #   AgentDevUIChatHub
│   ├── StaticAssets/           #   EmbeddedSpaAssets (embedded dist + <base href> injection)
│   └── README.md               #   packed package README
├── samples/
│   ├── MinimalMafHost/         # Option B reference host (~100 lines, zero config; local smoke test)
│   ├── functions/              # sample agent function descriptors (*.json)
│   └── workflows/              # sample workflow templates with diagrams
├── docs/                       # Diátaxis documentation (see Section 7)
└── .github/                    # issue/PR templates, CODEOWNERS, copilot-instructions.md
```

Key invariants: the solution holds **4 projects**; the package **embeds `frontend/dist`** (frontend must build before pack); backend listens on `http://localhost:5158`; frontend dev server on `http://localhost:5173` (strict port — CORS is bound to it); `backend/samples/workflows/` is the only place the backend writes to disk; agent/tool/executor state is in-memory and resets on restart (one `pirate`/"Jack Sparrow" agent, `runtimeKind: maf`, is re-seeded).

## Section 10: SDKs & Dependencies

| Dependency | Where | Why chosen / role |
| --- | --- | --- |
| `Microsoft.Agents.AI` 1.13.0 | CLI, backend | The Microsoft Agent Framework SDK — `ChatClientAgent`, `AgentSession`, native function tools drive the chat runtime |
| `Microsoft.Agents.AI.Abstractions` 1.13.0 | src/NetAgentDevUI | Abstractions-only dependency so the package works with whatever concrete MAF setup the host brings |
| `Microsoft.Extensions.AI` (+ `.OpenAI`, `.AzureAIInference`) | backend | Vendor-neutral `IChatClient` abstraction so the chat pipeline is independent of the Azure endpoint flavor |
| `Azure.AI.OpenAI` / `Azure.AI.Inference` | backend | Concrete clients for Azure OpenAI resp. Foundry model-inference endpoints (chosen at startup by endpoint host) |
| ASP.NET Core SignalR | backend, src/NetAgentDevUI | Push-based token streaming to the browser; groups keyed by conversation id |
| `Microsoft.AspNetCore.OpenApi` (+ pinned `Microsoft.OpenApi` 2.10.0) | backend | OpenAPI doc in Development; the pin patches a transitive advisory (NU1903) |
| OpenTelemetry (Hosting + AspNetCore + Http) 1.16.0 | backend | Tracing hooks for the chat/tool pipeline (exporter intentionally not configured) |
| Vue 3 / Vue Router 5 / Pinia 3 | frontend | Lightweight SPA with lazy-loaded views and store-owned server state |
| Vite 8 + `@vitejs/plugin-vue` | frontend | Fast dev server (HMR) and production bundling (`base: './'` for embedded relative URLs) |
| Tailwind CSS 4 (`@tailwindcss/vite`) | frontend | Utility styling; theme via `data-theme` attribute |
| `@microsoft/signalr` 10 | frontend | Chat streaming client with auto-reconnect |
| `feather-icons`, `@fontsource/inter` | frontend | Icons and self-hosted font (no CDN dependency) |

Full version tables: [docs/reference/dependencies.md](docs/reference/dependencies.md).

## Section 11: Configuration

- **Layering:** `backend/appsettings.json` (safe defaults, tracked) → `backend/appsettings.Development.json` (local, gitignored) → environment variables (`SECTION__SUB__KEY` form, highest precedence). No `IOptions<T>` — services read `IConfiguration` ad hoc.
- **Template:** `backend/appsettings.Development.Example.json` documents every section: `AzureAI` (`Enabled`, `Endpoint`, `ApiKey`, `Model`, `DeploymentName`), `Search:Bing`/`Search:Brave` (endpoint, key, locale/safe-search options), `KnowledgeBase:AzureAISearch` (`Endpoint`, `ApiKey`, `Index`). Placeholders name the env var to use for each secret.
- **Behavioral switches:** `AzureAI:Enabled=false` (default) → stub runtime, app works with zero secrets and chat returns setup guidance; `true` → startup fails fast unless Endpoint/ApiKey/Model are all present. Search/KB tools are enabled iff their keys are configured.
- **Runtime kinds:** `runtimeKind` on an agent is `maf` by default (`AgentRuntimeKinds.Maf`); `azure` is accepted as a legacy alias resolving to the same MAF runtime.
- **Frontend:** single variable `VITE_API_BASE` (default `http://localhost:5158`) in `frontend/.env.development` (template: `.env.example`); baked into the bundle at build time. **Standalone/dev only** — it must be unset when building `dist` for embedding, so the SPA resolves URLs same-origin relative to the injected `<base href>` (see `src/services/runtime-config.js`).
- **Package:** configured in code via `AgentDevUIOptions` (see Section 5), not via `IConfiguration`.
- Full key-by-key reference: [docs/reference/environment-variables.md](docs/reference/environment-variables.md).

## Section 12: Core Components & Logic

- **Chat pipeline — standalone backend:** `POST /api/chat/{agentId}` validates and returns `202` immediately; `AgentExecutionService` starts a background stream (deliberately on `CancellationToken.None`, cancellable only via `POST /api/chat/{conversationId}/stop`) that resolves the agent's `IAgentRuntime` by `RuntimeKind`. **`MafAgentRuntime`** materializes the agent definition as a `ChatClientAgent` (id, name, instructions, temperature, tools) over the configured `IChatClient`, maps the conversation to a framework `AgentSession` (multi-turn context is framework-managed; switching agents mid-conversation starts a fresh session), and streams updates. Each delta is pushed through `IHubContext<ChatHub>` to the SignalR group named after the conversation id as `ReceiveMessageUpdate` events (`started` → `text`/`toolCall`/`toolResult`* → `completed`/`error`). The frontend's `chat.store.handleDelta` appends text and renders tool activity as collapsible chips.
- **Tool execution:** the framework's **function-calling loop** invokes the native function tools that `MafAgentRuntime.BuildTools` creates (`AIFunctionFactory.Create` wrapping `IToolExecutor` via `ToolRouter`: `search`, `knowledge-base`, `run_workflow`, `format_web_results`; `search-bing`/`search-brave` alias to `search`). Disabled tools and catalog-only tools without executors are not exposed to the model. Search goes through `ConfigurableWebSearchProvider`, which honors per-tool `ExecutorConfig` (provider selection, `single`/`parallel` mode with URL-deduped merge). Tool invocations surface to the UI as `toolCall`/`toolResult` deltas.
- **Chat pipeline — package:** `MapAgentDevUI` maps minimal-API endpoints in a route group; **`ConversationRunManager`** owns in-flight conversations (202 + detached `Task.Run` stream, per-conversation `CancellationTokenSource`, a new message supersedes the previous stream) and broadcasts deltas via `AgentDevUIChatHub`. **`MafAgentSource`** (the default `IDevUIAgentSource`) lists auto-discovered keyed `AIAgent`s plus explicit registrations and runs them with framework sessions cached in `IMemoryCache` (sliding `ConversationIdleTimeout`).
- **Capability discovery:** `GET /api/capabilities` tells the SPA what the server supports — the full backend returns everything true with `runtimes:["maf"]` and framework info (`Microsoft Agent Framework` / `Microsoft.Agents.AI` / version); the package returns core-only (chat + read-only agents). The frontend's capabilities store gates nav/routes and falls back to all-enabled when the endpoint is absent.
- **Workflow catalog:** `WorkflowCatalogService` lazily loads `samples/workflows/catalog.json` (8 shipped templates in two YAML dialects plus illustrative C# files, each with a Mermaid diagram); `CreateAsync` sanitizes ids and writes definition/diagram files — the only runtime disk writes. The frontend renders diagrams with its own Mermaid-subset SVG renderer.
- **Environment snapshot:** `EnvironmentSnapshotService` aggregates registry/catalog counts and configuration for `GET /api/settings`, masking every API key before serialization.
- **Auth:** none, anywhere — by design. The standalone app is a localhost-only dev tool; the package inherits the host's security and the supported control is `.RequireAuthorization(...)` on the `MapAgentDevUI` return value. See [SECURITY.md](SECURITY.md) and [docs/concepts/security-model.md](docs/concepts/security-model.md) before adding any network exposure.
