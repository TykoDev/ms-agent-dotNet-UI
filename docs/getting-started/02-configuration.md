# 02 — Configuration

This tutorial connects the backend to real services: Azure AI for chat, and (optionally) web search and a knowledge base for tool calls. It builds on [01 — Installation](01-installation.md).

For an exhaustive list of every key, see the [Environment Variables Reference](../reference/environment-variables.md).

## How configuration works

The backend uses standard ASP.NET Core configuration layering. Values are read from, in increasing precedence:

1. `backend/appsettings.json` — safe, empty defaults (tracked in git).
2. `backend/appsettings.Development.json` — your local overrides (**gitignored**, never committed).
3. **Environment variables** — highest precedence; use `__` (double underscore) in place of `:` (e.g. `AzureAI:ApiKey` → `AZUREAI__APIKEY`).

The frontend has exactly one variable, `VITE_API_BASE`, read from `frontend/.env.development` (gitignored; template in `frontend/.env.example`).

> **Golden rule:** real secrets go in environment variables or the gitignored `appsettings.Development.json` — never in tracked files. See [SECURITY.md](../../SECURITY.md).

## Step 1: Create your local settings file

Copy the tracked template to the gitignored local file:

```powershell
Copy-Item backend/appsettings.Development.Example.json backend/appsettings.Development.json
```

## Step 2: Enable Azure AI chat

The chat playground streams responses from an Azure-hosted model via `Microsoft.Extensions.AI`. Two endpoint styles are supported:

| Style | Endpoint format | Client used |
| --- | --- | --- |
| **Azure OpenAI** | `https://<resource>.openai.azure.com/` | `AzureOpenAIClient` (deployment-based) |
| **Azure AI Foundry / model inference** | `https://<project>.services.ai.azure.com/models` | `ChatCompletionsClient` (model-id-based) |

Edit `backend/appsettings.Development.json`:

```json
{
  "AzureAI": {
    "Enabled": true,
    "Endpoint": "https://<resource-name>.openai.azure.com/",
    "Model": "gpt-4o-mini",
    "DeploymentName": ""
  }
}
```

- `Model` is the model id; `DeploymentName` is only relevant for Azure OpenAI and **defaults to `Model` when empty**.
- Leave `ApiKey` out of the file and set it as an environment variable instead:

```powershell
# Current session only
$env:AZUREAI__APIKEY = "<your-key>"

# Or persist for your user account
[Environment]::SetEnvironmentVariable("AZUREAI__APIKEY", "<your-key>", "User")
```

> When `AzureAI:Enabled` is `true`, the backend **fails fast at startup** with an `InvalidOperationException` if `Endpoint`, `ApiKey`, or `Model` is missing — an intentional guard against half-configured deployments.

## Step 3 (optional): Enable web search tools

Agents can call a `search` tool. Two providers are supported; configure one or both:

**Brave Search** (recommended; free tier available at <https://brave.com/search/api/>):

```powershell
$env:SEARCH__BRAVE__APIKEY = "<your-brave-key>"
```

**Bing Web Search:**

```powershell
$env:SEARCH__BING__APIKEY = "<your-bing-key>"
```

A search tool shows as *enabled* in the Tools view when its API key is present. When both providers are configured, the **Settings → Tool Executors** panel lets you pick which provider(s) the `search` tool uses and whether to query them in `single` or `parallel` mode (parallel merges and dedupes results by URL).

## Step 4 (optional): Enable the knowledge base

The `knowledge-base` tool queries an Azure AI Search index. All three values are required for the tool to be available:

```json
{
  "KnowledgeBase": {
    "AzureAISearch": {
      "Endpoint": "https://<service-name>.search.windows.net",
      "Index": "<your-index-name>"
    }
  }
}
```

```powershell
$env:KNOWLEDGEBASE__AZUREAISEARCH__APIKEY = "<your-search-key>"
```

## Step 5: Configure the frontend

```powershell
Copy-Item frontend/.env.example frontend/.env.development
```

The default content is already correct for local development:

```
VITE_API_BASE=http://localhost:5158
```

Only change this if you run the backend on a different port — and remember the backend's CORS policy only allows `http://localhost:5173` and `http://127.0.0.1:5173`, so the frontend must stay on its default port (Vite is configured with `strictPort: true`).

> `VITE_API_BASE` is for this standalone/dev setup only. When the SPA is embedded via the NuGet middleware it must be **unset** at frontend build time — see [Embedding the Dev UI](../guides/embedding-dev-ui.md#troubleshooting).

## Step 6: Verify

1. Start the backend and frontend (see [01 — Installation](01-installation.md), Step 5).
2. Open <http://localhost:5173/settings> — the **Environment** card shows Azure enabled/endpoint/model and masked environment values as the backend sees them.
3. Open <http://localhost:5173/playground>, pick the seeded **Jack Sparrow** agent, and send a message. You should see tokens stream in live.

## Where to next

→ Continue with [03 — Local Development](03-local-development.md) for the full development environment: debugging, hot reload, linting, and troubleshooting.
