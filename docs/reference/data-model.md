# Data Model Reference

All backend DTOs are immutable C# `record` types under `backend/Models/` (namespace `Backend.Models`), serialized as camelCase JSON. There is **no database** — see [Architectural Overview](../concepts/architectural-overview.md#state-model-in-memory-by-default-files-where-it-matters) for where each entity lives.

## Agents (`AgentModels.cs`)

### `AgentDefinition`

The canonical agent entity, stored in the in-memory `AgentRegistry`.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `id` | string | required | Unique key; upsert identity |
| `name` | string | required | Display name |
| `description` | string | `""` | |
| `runtimeKind` | string | `"maf"` | Microsoft Agent Framework runtime (`AgentRuntimeKinds.Maf`); `"azure"` is a legacy alias that resolves to it |
| `systemInstructions` | string | `""` | System prompt |
| `temperature` | double | `0.3` | |
| `tools` | string[] | `[]` | Tool ids (e.g. `search-brave`, `run_workflow`) |
| `workflows` | string[] | `[]` | Workflow template ids |
| `files` | string[] | `[]` | Reserved |
| `capabilities` | string[] | `[]` | Reserved |

### `AgentCreateRequest`

`POST /api/agents` body. Same shape as `AgentDefinition` minus `capabilities`; `description`, `systemInstructions`, `temperature`, `tools`, `workflows`, `files` are nullable/optional.

### `AgentCapability`

`(id, name, description)` — reserved supporting record.

## Chat (`ChatModels.cs`)

### `ChatStartRequest`

`POST /api/chat/{agentId}` body: `(conversationId: string, userMessage: string)` — both required, non-blank.

### `ChatDelta`

The streaming unit pushed over SignalR: `(conversationId: string, type: string, content: string)`.

`ChatDeltaTypes` constants: `started`, `text`, `toolCall`, `toolResult`, `completed`, `error`.

For `toolCall`, `content` is JSON `{ callId, name, arguments }`; for `toolResult`, JSON `{ callId, result }`. See the [delta table in the API reference](api-endpoints.md#chatdeltatype-values).

## Capabilities (`CapabilitiesController.cs`)

### `CapabilitiesResponse`

`GET /api/capabilities` response — feature discovery for the SPA.

| Property | Type | Notes |
| --- | --- | --- |
| `chat`, `agents`, `agentEditing`, `tools`, `workflows`, `executors`, `settings` | bool | All `true` on the full backend; the NuGet middleware enables only `chat` + `agents` |
| `runtimes` | string[] | `["maf"]` |
| `liveModelConfigured` | bool | `AzureAI:Enabled` |
| `framework` | `FrameworkInfo` | `(name, package, version)` — e.g. `("Microsoft Agent Framework", "Microsoft.Agents.AI", "1.13.0")` |

## Tools (`ToolModels.cs`)

### `ToolDefinition`

Catalog entity: `id` (req), `name` (req), `description` = `""`, `category` = `"tools"`, `metadata` = `{}` (string→string).

### `ToolSummary`

API projection of a tool: `(id, name, description, category, metadata, isEnabled: bool)`. `isEnabled` is computed per request (config presence + user override).

### `CustomToolRequest`

`POST /api/tools` body: `id` (req), `name` (req), optional `description`, `category` = `"tools"`, optional `metadata`.

### `ToolUpdateRequest` (defined inline in `ToolsController`)

`PUT /api/tools` body: `id` (req), optional `name`, `description`, `category`, `metadata`, `isEnabled`. Only `isEnabled` is persisted.

## Workflows (`WorkflowModels.cs`)

### `WorkflowTemplate`

Catalog entry, persisted in `samples/workflows/catalog.json`.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `id` | string | required | Sanitized on create (lowercase alnum + `-_.`) |
| `name` | string | required | |
| `description` | string | `""` | |
| `category` | string | `"templates"` | UI grouping (e.g. `dotnet/Agents`, `yaml/Research`) |
| `sourcePath` | string | `""` | Relative path to the definition file |
| `sourceType` | string | `"yaml"` | `yaml` \| `csharp` \| `other` |
| `diagramPath` | string? | null | Relative path to the diagram file |
| `diagramType` | string | `"mermaid"` | |
| `tags` | string[] | `[]` | |

### `WorkflowCreateRequest`

`POST /api/workflows` body: `[Required] id`, `[Required] name`, `description` = `""`, `category` = `"custom"`, `definition` = `""`, `definitionType` = `"yaml"`, `diagram` = `""`, `diagramType` = `"mermaid"`, `tags` = `[]`.

### `WorkflowCatalogResponse`

`{ templates: WorkflowTemplate[] }`.

### `WorkflowVisualization`

`(definition, definitionType, diagram, diagramType, tags)` — returned (with `id` added) by the `visualize` endpoint.

## Settings (`SettingsModels.cs`)

### `EnvironmentSummary`

`GET /api/settings` response.

| Property | Type | Notes |
| --- | --- | --- |
| `azureEnabled` | bool | `AzureAI:Enabled` |
| `azureEndpoint` / `azureModel` | string? | Non-secret Azure values |
| `agentCount` / `toolCount` / `workflowCount` | int | |
| `generatedAt` | DateTimeOffset | Snapshot timestamp |
| `agentIds` / `workflowIds` / `toolIds` | string[] | |
| `envVars` | `EnvVarInfo[]` | Config values, secrets masked |
| `agents` | `AgentInfo[]` | `(id, name, description?, runtimeKind, toolCount, workflowCount)` |
| `tools` | `ToolInfo[]` | `(id, name, category, description?)` |
| `workflows` | `WorkflowInfo[]` | `(id, name, category)` |

### `EnvVarInfo`

`(name, value?, isSecret = false, source = "config")` — `source` ∈ `config` | `environment` | `user-secrets`. Secret values are replaced with bullet characters (max 8) before serialization.

## Service-layer records (defined beside their services)

| Record | File | Shape |
| --- | --- | --- |
| `ExecutorConfig` | `ExecutorConfigService.cs` | `tool` (req), `mode` = `"single"` (`single` \| `parallel`), `selectedProviders` = `[]` |
| `ToolCall` | `IToolExecutor.cs` | `(name: string, arguments: JsonElement)` — a tool invocation from the framework's function-calling loop |
| `ToolResult` | `IToolExecutor.cs` | `(name: string, payload: object)` |
| `WebSearchResult` | `WebSearchExecutor.cs` | `(title, url, snippet)` |
| `KbResult` | `KnowledgeBaseExecutor.cs` | `(sourceId, title, url, chunk, score?)` |
| `WorkflowRunResult` | `WorkflowToolExecutor.cs` | `(workflowId, query, packet)` — `packet` = `{ query, web, fetched, knowledgeBase }` |

## Service interfaces (contracts)

| Interface | Implemented by | Purpose |
| --- | --- | --- |
| `IAgentRegistry` | `AgentRegistry` | `GetAllAsync` / `GetByIdAsync` / `UpsertAsync` |
| `IAgentService` | `AgentExecutionService` | `StreamResponseAsync` / `StartStreamAsync` / `StopAsync` |
| `IAgentRuntime` | `MafAgentRuntime`, `StubAgentRuntime` | Streaming per `RuntimeKind` (`maf`; `azure` legacy alias) |
| `IToolCatalog` | `ToolCatalogService` | Tool listing + custom tool registration |
| `IToolStateService` | `ToolStateService` | Per-tool enabled overrides |
| `IToolRouter` | `ToolRouter` | Executor resolution by name (+ `search-*` aliases) |
| `IToolExecutor` | `SearchToolExecutor`, `KnowledgeBaseToolExecutor`, `RunWorkflowToolExecutor`, `FormatResultsToolExecutor` | Named tool execution |
| `IWebSearchProvider` | `ConfigurableWebSearchProvider` (→ Bing/Brave) | Web search |
| `IKnowledgeBaseProvider` | `AzureAISearchProvider` | KB retrieval |
| `IWorkflowRunner` | `SimpleWorkflowRunner` | search → fetch → KB packet |
| `IWorkflowCatalog` | `WorkflowCatalogService` | File-backed template catalog |
| `IExecutorConfigService` | `ExecutorConfigService` | Provider/mode config per tool |
| `IEnvironmentSnapshot` | `EnvironmentSnapshotService` | Masked environment summary |

## Frontend store shapes (Pinia)

| Store | Key state |
| --- | --- |
| `chat` | `agentId`, `conversationId` (uuid), `history[]`, `connectionState`, `isStreaming`, `logs[]`, `agents[]`, `operation {id, startedAt, inputLength, outputChars}` |
| `agent-directory` | `items: AgentDefinition[]`, loading/error flags for load/create/update |
| `tools` | `items: ToolSummary[]` (normalized), `lastFetched`, loading/saving flags |
| `workflows` | `templates: WorkflowTemplate[]`, preview fields (`previewDiagram`, `previewDefinition`, `previewTags`, …) |
| `capabilities` | `caps` (the `/api/capabilities` response, or an all-enabled fallback), getters like `sectionEnabled(section)`, `defaultRuntime`, `frameworkLabel` |

## Workflow catalog file format (`samples/workflows/catalog.json`)

```json
{
  "templates": [
    {
      "id": "workflow_deepresearch",
      "name": "Deep Research Orchestrator",
      "description": "…",
      "category": "yaml/Research",
      "definitionPath": "definitions/deepresearch.yaml",
      "definitionType": "yaml",
      "diagramPath": "diagrams/deepresearch.mmd",
      "diagramType": "mermaid",
      "tags": ["multi-agent", "planning", "azure-agent"]
    }
  ]
}
```

Parsed case-insensitively, comments and trailing commas tolerated. Entries with a blank id/name or an unresolvable `definitionPath` are skipped with a warning.
