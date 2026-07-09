# Environment Variables Reference

Complete reference of every configuration key and environment variable used in the project.

**How keys map to environment variables:** the backend uses standard ASP.NET Core configuration. Any key `Section:Sub:Key` can be set as the environment variable `SECTION__SUB__KEY` (double underscore replaces `:`), which takes precedence over `appsettings*.json`. The frontend uses Vite's `import.meta.env` with `VITE_`-prefixed variables baked in at build/dev-server start.

## Quick reference table

| Variable / key | Required | Default | Description |
| --- | --- | --- | --- |
| `AzureAI:Enabled` (`AZUREAI__ENABLED`) | No | `false` | Master switch for the Microsoft Agent Framework chat runtime (`MafAgentRuntime`); `false` = stub runtime |
| `AzureAI:Endpoint` (`AZUREAI__ENDPOINT`) | If Enabled | — | Azure OpenAI resource root or Foundry `/models` endpoint |
| `AzureAI:ApiKey` (`AZUREAI__APIKEY`) | If Enabled | — | 🔒 Azure API key |
| `AzureAI:Model` (`AZUREAI__MODEL`) | If Enabled | — | Model id (e.g. `gpt-4o-mini`) |
| `AzureAI:DeploymentName` (`AZUREAI__DEPLOYMENTNAME`) | No | falls back to `Model` | Azure OpenAI deployment name |
| `Search:Bing:Endpoint` | No | `https://api.bing.microsoft.com` | Bing Web Search base URL |
| `Search:Bing:ApiKey` (`SEARCH__BING__APIKEY`) | No | `""` | 🔒 Bing key; presence enables the `search-bing` tool |
| `Search:Bing:Market` | No | `en-US` | Bing `mkt` parameter |
| `Search:Bing:SafeSearch` | No | `Moderate` | `Off` \| `Moderate` \| `Strict` |
| `Search:Brave:Endpoint` | No | `https://api.search.brave.com/res/v1/web/search` | Brave Search URL |
| `Search:Brave:ApiKey` (`SEARCH__BRAVE__APIKEY`) | No | `""` | 🔒 Brave key; presence enables the `search-brave` tool |
| `Search:Brave:Country` | No | `us` | Brave `country` parameter |
| `Search:Brave:SearchLang` | No | `en` | Brave `search_lang` |
| `Search:Brave:UILang` | No | `en` | Brave `ui_lang` |
| `Search:Brave:SafeSearch` | No | `moderate` | `off` \| `moderate` \| `strict` |
| `Search:Brave:DefaultCount` | No | `5` | Default result count (informational in snapshot) |
| `KnowledgeBase:AzureAISearch:Endpoint` | No | `""` | Azure AI Search service endpoint |
| `KnowledgeBase:AzureAISearch:ApiKey` (`KNOWLEDGEBASE__AZUREAISEARCH__APIKEY`) | No | `""` | 🔒 Azure AI Search key |
| `KnowledgeBase:AzureAISearch:Index` | No | `""` | Index name (all three KB values required for the tool) |
| `Logging:LogLevel:*` | No | `Information` / `Microsoft.AspNetCore=Warning` | Standard .NET log levels |
| `AllowedHosts` | No | `*` | ASP.NET host filtering |
| `ASPNETCORE_ENVIRONMENT` | No | `Development` (launch profile) | `Development` enables the OpenAPI endpoint |
| `ASPNETCORE_URLS` | No | `http://localhost:5158` (launch profile) | Backend listen URL(s) |
| `VITE_API_BASE` (frontend) | No | `http://localhost:5158` | Backend base URL for REST + SignalR |

🔒 = sensitive; never commit.

## Categorized documentation

### Azure AI (chat)

- **`AzureAI:Enabled`** — bool. When `false` (default), `StubAgentRuntime` answers chats with setup guidance and no Azure credentials are needed. When `true`, the Microsoft Agent Framework runtime (`MafAgentRuntime`) is registered and the backend **throws at startup** unless `Endpoint`, `ApiKey`, and `Model` are all set.
- **`AzureAI:Endpoint`** — two accepted formats, auto-detected by host:
  - Azure OpenAI: `https://<resource>.openai.azure.com/` (deployment-based client)
  - Azure AI Foundry / model inference: `https://<project>.services.ai.azure.com/models` (`/models` is auto-appended if missing)
- **`AzureAI:ApiKey`** — 🔒 sent as an `api-key`-style credential (`AzureKeyCredential`). Set via `AZUREAI__APIKEY`; never in tracked files.
- **`AzureAI:Model`** — model id used for inference and shown in Settings.
- **`AzureAI:DeploymentName`** — Azure OpenAI only; empty means "same as `Model`".

### Web search tools

Presence of an API key makes the corresponding tool available (shown enabled in the Tools view); both providers can be active simultaneously and combined via **Settings → Tool Executors** (`single`/`parallel` modes).

- **Bing** (`Search:Bing:*`) — key sent as `Ocp-Apim-Subscription-Key`.
- **Brave** (`Search:Brave:*`) — key sent as `X-Subscription-Token`. Free tier: <https://brave.com/search/api/>.

### Knowledge base

**`KnowledgeBase:AzureAISearch:{Endpoint,ApiKey,Index}`** — all three required for the `knowledge-base` tool to be available. Key sent as `api-key` header; REST api-version `2024-07-01`.

### Frontend

**`VITE_API_BASE`** — resolved in `frontend/src/services/runtime-config.js`; also used for the SignalR hub URL (`{VITE_API_BASE}/chathub`). Set in `frontend/.env.development` (dev) or as an environment variable before `pnpm build` (it is **baked into the bundle at build time**). Format: origin without trailing slash. **Standalone/dev only** — when the SPA is embedded via the `NetAgentDevUI` NuGet middleware it must be **unset**, so the app falls back to same-origin URLs resolved from the server-injected `<base href>` (see [Embedding the Dev UI](../guides/embedding-dev-ui.md#troubleshooting)).

## Example configurations

### Minimal development (no external services)

Nothing required. Both apps run with defaults; chat returns setup guidance.

```
# frontend/.env.development
VITE_API_BASE=http://localhost:5158
```

### Full local development (Azure chat + Brave search + KB)

`backend/appsettings.Development.json` (gitignored):

```json
{
  "AzureAI": {
    "Enabled": true,
    "Endpoint": "https://my-resource.openai.azure.com/",
    "Model": "gpt-4o-mini"
  },
  "KnowledgeBase": {
    "AzureAISearch": {
      "Endpoint": "https://my-search.search.windows.net",
      "Index": "my-index"
    }
  }
}
```

Secrets as environment variables (PowerShell):

```powershell
$env:AZUREAI__APIKEY = "<azure-key>"
$env:SEARCH__BRAVE__APIKEY = "<brave-key>"
$env:KNOWLEDGEBASE__AZUREAISEARCH__APIKEY = "<search-key>"
```

### Production-style (everything via environment)

```
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://0.0.0.0:8080
AZUREAI__ENABLED=true
AZUREAI__ENDPOINT=https://my-resource.openai.azure.com/
AZUREAI__APIKEY=<from secret store>
AZUREAI__MODEL=gpt-4o-mini
SEARCH__BRAVE__APIKEY=<from secret store>
KNOWLEDGEBASE__AZUREAISEARCH__ENDPOINT=https://my-search.search.windows.net
KNOWLEDGEBASE__AZUREAISEARCH__APIKEY=<from secret store>
KNOWLEDGEBASE__AZUREAISEARCH__INDEX=my-index
```

> See [Deploying to Production](../guides/deploying-to-production.md) before using this — the app requires hardening first.

## Security best practices

- **Never commit**: any `ApiKey` value, `appsettings.Development.json`, or `.env.development`. The `.gitignore` already excludes them; only `*.Example` / `.env.example` templates are tracked.
- **Prefer env vars over local JSON for secrets** — they can't be accidentally staged.
- **Rotation**: if a key ever lands in a commit (even a deleted one), treat it as leaked and rotate it at the provider.
- Secrets returned by `GET /api/settings` are masked server-side; don't add config surface that bypasses `EnvironmentSnapshotService` masking.

## Troubleshooting

| Problem | Check |
| --- | --- |
| Chat says "configure Azure" despite settings | Is `AzureAI:Enabled` actually `true` in a file the backend reads? Env var `AZUREAI__ENABLED=true` overrides all files. |
| Startup `InvalidOperationException` about AzureAI | One of Endpoint/ApiKey/Model is empty. Env vars set in another terminal session aren't visible — set them in the session running `dotnet run`. |
| Tool shows disabled though key is set | Key must be non-empty in the backend's effective config. Verify via `GET /api/settings` (masked value should appear). |
| Frontend hits the wrong backend | `VITE_API_BASE` is read at dev-server start / build time — restart `pnpm dev` after editing `.env.development`. |
| Verifying what the backend actually loaded | `Invoke-RestMethod http://localhost:5158/api/settings` — the `envVars` list shows effective values with secrets masked. |
