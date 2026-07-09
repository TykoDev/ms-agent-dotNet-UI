# How to Deploy to Production

**Goal:** understand what it takes to run NetAgentDevUI anywhere other than a developer's machine — and what must change first.

## ⚠️ Read this first

NetAgentDevUI is a **local development tool by design**. As shipped it must **not** be deployed to any shared or public network, because:

- There is **no authentication or authorization** — every endpoint and the SignalR hub are anonymous, and several endpoints mutate server state and write files to disk (`POST /api/workflows`).
- It is **HTTP only** — no HTTPS profile, no `UseHttpsRedirection`.
- CORS is hardcoded to the local Vite origins.
- Agent/tool state is **in-memory** with no persistence — a restart loses everything except workflows.
- The workflow runner performs **server-side HTTP fetches of arbitrary search-result URLs** (SSRF-adjacent) with no URL allowlist.

See the [Security Model](../concepts/security-model.md) for the full threat model. The rest of this guide covers (A) the hardening checklist required before any real deployment, (B) the mechanics of publishing each component, and (C) the NuGet-middleware case, which inherits its host's posture.

## A. Hardening checklist (required before exposure)

1. **Add authentication** — e.g. Microsoft Entra ID via `Microsoft.Identity.Web`, `AddAuthentication` + `UseAuthentication`/`UseAuthorization` in `backend/Program.cs`, and `[Authorize]` on all controllers and `ChatHub`. SignalR needs token auth (access token in the query string on WebSocket connect).
2. **Enable HTTPS** — terminate TLS at a reverse proxy (recommended) or add an HTTPS profile + `UseHttpsRedirection`.
3. **Fix CORS** — replace the `DevCors` origins with your real frontend origin(s); keep `AllowCredentials` for SignalR.
4. **Externalize secrets** — Azure Key Vault or your platform's secret store; never ship keys in `appsettings.*`. All secrets are already env-var-driven (`AZUREAI__APIKEY`, etc.), so any secret injector works.
5. **Persist state** — replace the in-memory `AgentRegistry`, `ToolStateService`, and `ExecutorConfigService` with database-backed implementations (they're interface-based, so this is a swap, not a rewrite). Move the file-backed workflow catalog off the app's local disk if you run more than one instance.
6. **Constrain the workflow runner** — add a URL allowlist/denylist (block private IP ranges) to `SimpleWorkflowRunner` before letting it fetch pages on a server with network access to internal resources.
7. **Add rate limiting and request size limits** — chat kicks off background LLM streams billed to your Azure account; unauthenticated or unthrottled access is a cost exposure.
8. **Configure telemetry export** — see [Setting Up Monitoring](setting-up-monitoring.md).

## B. Publishing the components

### Backend (ASP.NET Core)

```powershell
dotnet publish backend/NetAgentDevUI.Backend.csproj -c Release -o publish/backend
```

Notes:

- The `samples/` folder is copied to the output automatically (`PreserveNewest`) — the workflow catalog needs it at runtime, and the app writes new workflow definitions there. Ensure the process user has **write access** to `<content-root>/samples/workflows/`.
- `appsettings.Development.json` is explicitly excluded from publish output — production config comes from environment variables or your host's config system.
- Set `ASPNETCORE_ENVIRONMENT=Production` (disables the OpenAPI endpoint, which is Development-only) and `ASPNETCORE_URLS` (e.g. `http://0.0.0.0:8080` behind a proxy).

Run it:

```powershell
dotnet publish/backend/NetAgentDevUI.Backend.dll
```

### Frontend (static SPA)

```powershell
Set-Location frontend
pnpm install --frozen-lockfile
pnpm build   # output in frontend/dist/
```

`VITE_API_BASE` is baked in **at build time** — set it before building:

```powershell
$env:VITE_API_BASE = "https://api.your-domain.example"
pnpm build
```

Serve `frontend/dist/` from any static host (Azure Static Web Apps, nginx, CDN). Because the router uses `createWebHistory`, configure an **SPA fallback** so unknown paths rewrite to `index.html`.

### Reverse-proxy notes (nginx example)

- Proxy `/api/*` and `/chathub` to the backend; serve the SPA for everything else.
- SignalR needs WebSocket upgrade headers on `/chathub`:

```nginx
location /chathub {
    proxy_pass http://backend:8080;
    proxy_http_version 1.1;
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection "upgrade";
}
```

- If frontend and backend share one origin behind the proxy, you can tighten CORS to same-origin only.

### Containers

There is no official Docker support yet; a reference containerization recipe (multi-stage Dockerfiles + compose) is documented in the [Docker Reference](../reference/docker-reference.md).

## C. Embedding via the NuGet package: auth is your host's

The `NetAgentDevUI` middleware ([embedding guide](embedding-dev-ui.md)) is a different deployment story from the standalone app: it runs **inside your ASP.NET Core host**, so it inherits whatever that host already has — TLS termination, authentication, logging, rate limiting. The package itself ships **no authentication**, but unlike the standalone backend it gives you a first-class hook: `MapAgentDevUI` returns a convention builder covering the SPA, the API, *and* the SignalR hub, so one call secures the entire surface:

```csharp
app.MapAgentDevUI("/dev-ui").RequireAuthorization("DevUiPolicy");
```

Rules of thumb:

- **Never map it unsecured on a host that is reachable beyond localhost.** Chat turns invoke your registered agents — on a live model endpoint that is direct cost and prompt-injection exposure.
- SignalR under an auth policy needs token auth on the WebSocket connect (access token in the query string), same as any authorized hub in your host.
- The middleware keeps conversation sessions in `IMemoryCache` (sliding idle timeout) — single-instance semantics, like the standalone backend.
- The embedded SPA is served same-origin under your prefix, so no CORS configuration is needed for it.

## Post-deployment verification

1. `GET /api/settings` returns the expected environment summary with secrets masked.
2. Chat streams end-to-end over the proxied `/chathub` WebSocket.
3. Confirm the OpenAPI endpoint is **absent** (`/openapi/v1.json` → 404 in Production).
4. Confirm unauthenticated requests are rejected (after step A.1).
5. Watch traces/logs for the first real sessions ([monitoring guide](setting-up-monitoring.md)).
