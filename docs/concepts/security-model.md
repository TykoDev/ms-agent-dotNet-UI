# Security Model

This document explains the project's security posture: what it defends against, what it deliberately does not, and why. The reporting process lives in [SECURITY.md](../../SECURITY.md).

## Threat model: a local development tool

NetAgentDevUI's security model is scoped to **one developer, one machine, localhost**. Within that scope the design invests in exactly two things:

1. **Keeping secrets out of source control.**
2. **Failing safe when services aren't configured.**

Everything else — authentication, transport security, multi-user isolation — is explicitly out of scope *as shipped*, and the [production deployment guide](../guides/deploying-to-production.md) treats adding them as mandatory before any other exposure.

## What is deliberately absent (and why that's a real constraint)

| Absent | Consequence | Design rationale |
| --- | --- | --- |
| Authentication / authorization | Every REST endpoint and the SignalR hub are anonymous; anyone who can reach port 5158 can create agents, toggle tools, start billable chat streams, and **write workflow files to disk** | Zero-friction local iteration; adding auth to a single-user localhost tool would be ceremony without a threat |
| HTTPS | Traffic is plaintext HTTP | Localhost loopback; no wire to protect |
| Rate limiting | Chat endpoints can trigger unbounded billable Azure calls | Single trusted user assumed |
| Persistent audit trail | No record of who changed what | In-memory state resets on restart anyway |

The compensating control is **binding**: the backend listens on `http://localhost:5158` only, and CORS restricts browser-origin calls to the Vite dev origins (`http://localhost:5173`, `http://127.0.0.1:5173`, credentials allowed because SignalR requires it). CORS is a browser courtesy, not an access control — any non-browser client on the machine can call the API, and that's accepted.

> **The one rule that follows from all of this: never expose port 5158 beyond your machine** — no port-forwarding, no `0.0.0.0` binding, no tunneling — without completing the [hardening checklist](../guides/deploying-to-production.md#a-hardening-checklist-required-before-exposure).

## Secrets handling

Secrets are the one area where the project is strict even locally:

- **Tracked config carries no secrets.** `appsettings.json` ships empty values; `appsettings.Development.Example.json` ships placeholders that name the env var to use instead.
- **Local secrets live in gitignored files or env vars.** `.gitignore` excludes `appsettings.*.json` (except the base and the Example) and all `.env*` files (except `.env.example`). Environment variables use the ASP.NET `__` convention: `AZUREAI__APIKEY`, `SEARCH__BRAVE__APIKEY`, `SEARCH__BING__APIKEY`, `KNOWLEDGEBASE__AZUREAISEARCH__APIKEY`.
- **Secrets are masked on the way out.** `GET /api/settings` exposes an environment snapshot for the Settings view; `EnvironmentSnapshotService` masks every key-like value (`AzureAI:ApiKey`, `Search:*:ApiKey`, `KnowledgeBase:*:ApiKey`) with bullet characters before it leaves the process.
- **Build output is kept clean.** The csproj explicitly prevents `appsettings.Development.json` from being copied to build/publish output.
- **Outbound key usage** is header-based per provider: `api-key` (Azure OpenAI / AI Search), `Ocp-Apim-Subscription-Key` (Bing), `X-Subscription-Token` (Brave).

## Fail-safe configuration

- With `AzureAI:Enabled=false` (the default), the **stub runtime** answers chat with setup guidance — the app never half-works against a misconfigured model endpoint.
- With `AzureAI:Enabled=true`, startup **fails fast** if `Endpoint`, `ApiKey`, or `Model` is missing, rather than failing lazily on the first chat.
- Search and knowledge-base tools are **availability-gated by config presence**: no key → tool shows as disabled. Providers fail soft (log + empty results) rather than surfacing raw provider errors into conversations.

## Input validation and injection surface

- Controllers validate explicitly and return `400` on missing/blank required fields (ids, names, conversation ids, messages).
- Workflow ids are **sanitized before touching the filesystem** (lowercased, restricted to alphanumerics plus `-_.`, spaces collapsed to `-`), which constrains path traversal on the only disk-writing endpoint (`POST /api/workflows`).
- There is no SQL anywhere (no database), so SQL injection is structurally absent.
- Model output is rendered as text/markdown in the SPA; contributions must keep it that way (no `v-html` on raw model or tool output).

## Known residual risks (accepted locally, blocking for deployment)

1. **Model-directed tool execution.** The Microsoft Agent Framework runtime exposes the agent's declared tools as native function tools; the model decides when to call them. The blast radius is capped — only four named executors exist, with result-count clamps — but a prompt-injected model can still trigger searches, knowledge-base queries, and workflow runs.
2. **SSRF-adjacent page fetching.** `SimpleWorkflowRunner` HTTP-GETs the top search-result URLs server-side. Mitigations: 10-second timeout, html/text content types only, 20k-char truncation, top-3 results. **Not** mitigated: no allowlist/denylist, so on a machine with reachable internal services, crafted search results could probe them. Acceptable on a dev laptop; must be fixed before server deployment.
3. **Disk writes from an unauthenticated endpoint.** `POST /api/workflows` writes files under `samples/workflows/`. Sanitized filenames and a fixed directory bound the risk, but it remains an unauthenticated write primitive.
4. **Cost exposure.** Anyone with access to the port can start Azure-billed streams. Locally that's you; anywhere else it's an incident.

## Dependency security

- `Microsoft.OpenApi` is pinned (currently `2.10.0`) specifically to patch a transitive vulnerability (NU1903 / GHSA-v5pm-xwqc-g5wc) pulled in by `Microsoft.AspNetCore.OpenApi`. Keep the pin until upstream resolves it.
- Routine scanning: `dotnet list package --vulnerable --include-transitive` and `pnpm audit` (see [Run Tests](../guides/run-tests.md#dependency-health-checks-occasional)).

## Reporting

Suspected vulnerabilities go through **GitHub private vulnerability reporting**, never public issues — full process in [SECURITY.md](../../SECURITY.md).
