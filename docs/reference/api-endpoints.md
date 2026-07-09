# API Endpoints Reference

Complete reference for the backend HTTP API and SignalR hub. Base URL (default): `http://localhost:5158`.

- All controllers use the route template `api/[controller]`.
- **No authentication** — every endpoint is anonymous (see [Security Model](../concepts/security-model.md)).
- In Development, the generated OpenAPI document is served at `GET /openapi/v1.json`.
- Request/response types are defined in the [Data Model Reference](data-model.md).

> **NuGet middleware variant:** when the dev UI is embedded via the `NetAgentDevUI` package, a **core subset** of this surface is mapped under the chosen prefix — `{prefix}/api/agents`, `{prefix}/api/capabilities`, `{prefix}/api/chat/{agentId}`, `{prefix}/api/chat/{conversationId}/stop`, and the `{prefix}/chathub` hub (same `ReceiveMessageUpdate` contract). Its `capabilities` response reports `agentEditing`/`tools`/`workflows`/`executors`/`settings` as `false`. See [Embedding the Dev UI](../guides/embedding-dev-ui.md).

## Agents — `api/agents`

| Method | Route | Body | Success | Errors |
| --- | --- | --- | --- | --- |
| GET | `/api/agents` | — | `200` → `AgentDefinition[]` (sorted by name) | — |
| POST | `/api/agents` | `AgentCreateRequest` | `201` → `AgentDefinition` | `400` if body missing or `id`/`name` blank |

`POST` is an **upsert**: an existing `id` is updated, a new one created. Agent state is in-memory; a backend restart resets it to the single seeded sample agent (`pirate` / "Jack Sparrow").

Example:

```powershell
Invoke-RestMethod http://localhost:5158/api/agents -Method Post -ContentType 'application/json' -Body '{
  "id": "researcher",
  "name": "Researcher",
  "runtimeKind": "maf",
  "systemInstructions": "You are a careful research assistant.",
  "temperature": 0.2,
  "tools": ["search-brave"],
  "workflows": ["workflow_deepresearch"]
}'
```

## Chat — `api/chat`

| Method | Route | Body | Success | Errors |
| --- | --- | --- | --- | --- |
| POST | `/api/chat/{agentId}` | `ChatStartRequest` (`conversationId`, `userMessage`) | `202` → `{ conversationId, status: "started" }` | `400` if `conversationId` or `userMessage` blank |
| POST | `/api/chat/{conversationId}/stop` | — | `200` → `{ conversationId, stopped: bool }` | — |

`POST /api/chat/{agentId}` returns immediately; the response **streams over SignalR**, not HTTP. The client must have joined the SignalR group for `conversationId` first (see hub contract below). The background stream is detached from the HTTP request lifetime and is cancelled only via the `stop` endpoint (`stopped` reports whether an in-flight stream was found).

## Capabilities — `api/capabilities`

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/capabilities` | `200` → `CapabilitiesResponse` |

Feature discovery: the SPA calls this once at boot and hides nav sections/controls the host doesn't support. The full backend enables everything:

```json
{
  "chat": true, "agents": true, "agentEditing": true,
  "tools": true, "workflows": true, "executors": true, "settings": true,
  "runtimes": ["maf"],
  "liveModelConfigured": false,
  "framework": { "name": "Microsoft Agent Framework", "package": "Microsoft.Agents.AI", "version": "1.13.0" }
}
```

`liveModelConfigured` reflects `AzureAI:Enabled`. The NuGet middleware's variant of this endpoint reports the read-only core surface (only `chat` and `agents` true). If the endpoint is unavailable (older backend), the frontend falls back to all-enabled.

## Tools — `api/tools`

| Method | Route | Query / Body | Success | Errors |
| --- | --- | --- | --- | --- |
| GET | `/api/tools` | `?category=` (optional) | `200` → `ToolSummary[]` (sorted by category, name) | — |
| POST | `/api/tools` | `CustomToolRequest` | `201` → `ToolSummary` | `400` if `id`/`name` blank |
| PUT | `/api/tools` | `ToolUpdateRequest` (`id` required; only `isEnabled` is persisted) | `200` → `ToolSummary` | `400` if `id` blank or unknown |

`IsEnabled` semantics: for `search-bing`, `search-brave`, and `knowledge-base`, availability is derived from configuration presence (API key set); a user override via `PUT` wins. Other tools default to enabled. For built-in tools, name/category/metadata edits in `PUT` are **not** persisted — only the enabled flag.

## Workflows — `api/workflows`

| Method | Route | Body | Success | Errors |
| --- | --- | --- | --- | --- |
| GET | `/api/workflows` | — | `200` → `WorkflowCatalogResponse` (`{ templates: WorkflowTemplate[] }`) | — |
| POST | `/api/workflows` | `WorkflowCreateRequest` (`id`, `name` required) | `201` → `WorkflowTemplate` | `400` on validation failure |
| GET | `/api/workflows/{id}/visualize` | — | `200` → `{ id, definition, definitionType, diagram, diagramType, tags }` | `404` if id unknown or definition file missing |

`POST` **writes to disk**: the definition is saved to `samples/workflows/definitions/<sanitized-id>.<ext>` (`yaml`/`cs`/`json`), the optional diagram to `diagrams/<sanitized-id>.<ext>` (`mmd`/`puml`/`txt`), and `catalog.json` is updated. Ids are sanitized to lowercase alphanumerics plus `-_.`. If a template has no diagram file, `visualize` generates a fallback Mermaid diagram.

## Executors — `api/executors`

| Method | Route | Body | Success | Errors |
| --- | --- | --- | --- | --- |
| GET | `/api/executors` | — | `200` → `{ items: ExecutorConfig[], providers: { [tool]: string[] } }` | — |
| PUT | `/api/executors` | `ExecutorConfig` (`tool` required) | `204` (no body) | `400` if `tool` blank |

Controls provider selection per tool (e.g. `search` → `bing`, `brave`, or both) and execution `mode` (`single` or `parallel`; parallel queries all selected providers and merges results deduplicated by URL). State is in-memory, seeded from configuration presence at startup.

## Settings — `api/settings`

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/settings` | `200` → `EnvironmentSummary` |

Environment snapshot: Azure enabled/endpoint/model, agent/tool/workflow counts and ids, per-item detail lists, and configuration values with **secrets masked** before leaving the process.

## SignalR hub — `/chathub`

Connect with the `@microsoft/signalr` client (WebSocket with automatic negotiation; CORS credentials required).

### Client → server methods

| Method | Parameters | Behavior |
| --- | --- | --- |
| `JoinConversation` | `conversationId: string` | Adds the connection to the SignalR group named `conversationId` (no-op if blank) |
| `LeaveConversation` | `conversationId: string` | Removes the connection from that group |

### Server → client events

| Event | Payload | Notes |
| --- | --- | --- |
| `ReceiveMessageUpdate` | `ChatDelta` — `{ conversationId, type, content }` | Sent to the conversation's group during a chat stream |

### `ChatDelta.type` values

| Type | Meaning | `content` |
| --- | --- | --- |
| `started` | Stream began | empty/informational |
| `text` | Incremental model output | token(s) / markdown fragment |
| `toolCall` | The agent invoked a function tool | JSON: `{ "callId", "name", "arguments" }` |
| `toolResult` | A function tool returned | JSON: `{ "callId", "result" }` (matched to the call by `callId`) |
| `completed` | Stream finished normally | empty |
| `error` | Stream failed, was rejected, or Azure is not configured (stub runtime guidance) | human-readable message |

The frontend renders `toolCall`/`toolResult` pairs as collapsible tool-activity chips in the transcript. (The NuGet middleware can flatten them into plain `text` deltas via its `InlineToolEventsAsText` option.)

### Typical client sequence

```text
connect → JoinConversation(convId) → POST /api/chat/{agentId} {convId, message}
        → ReceiveMessageUpdate(started) → ReceiveMessageUpdate(text | toolCall | toolResult)* → ReceiveMessageUpdate(completed | error)
```

On reconnect, the client must re-invoke `JoinConversation` (the shipped frontend does this in its `onreconnected` handler).

## CORS

Policy `DevCors`: origins `http://localhost:5173` and `http://127.0.0.1:5173`; any header, any method, credentials allowed. Non-browser clients (curl, PowerShell) are unaffected by CORS.

## Status code conventions

- `202 Accepted` — chat start (work continues in background over SignalR).
- `201 Created` — agent/tool/workflow creation, with a `Location` header pointing at the relevant GET.
- `204 No Content` — executor config upsert.
- `400 Bad Request` — validation failures, with a plain-text or ProblemDetails message.
- `404 Not Found` — unknown workflow id on `visualize`.
