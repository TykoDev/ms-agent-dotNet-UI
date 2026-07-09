# Security Policy

## Security policy overview

This repository ships two things with two different security postures:

1. **The standalone dev app** (`backend/` + `frontend/`) — a **local development tool** for the Microsoft Agent Framework, scoped to a single developer on a single machine. It is strict about keeping secrets out of source control and failing safe when services are unconfigured, and deliberately omits authentication, HTTPS, and multi-user controls. The full posture — including known residual risks — is documented in [docs/concepts/security-model.md](docs/concepts/security-model.md).
2. **The `NetAgentDevUI` NuGet middleware package** (`src/NetAgentDevUI/`) — a drop-in dev UI mapped into **someone else's ASP.NET Core host**. The package ships **no authentication of its own** and inherits the host's security configuration; see below for the supported control.

### Standalone dev app (Option A)

- The backend binds to `localhost:5158` and has **no authentication** on its API endpoints or SignalR hub. Several endpoints mutate server-side state and one writes files to disk. **Do not expose it on a public network or deploy it as-is** — see the [hardening checklist](docs/guides/deploying-to-production.md) first.
- CORS is restricted to the local Vite dev-server origins (`http://localhost:5173`, `http://127.0.0.1:5173`).

### NuGet middleware package (Option B)

- `MapAgentDevUI("/dev-ui")` maps the embedded SPA, the REST API, and the SignalR hub under one prefix, with **no auth shipped**. The supported control is attaching the host's own policy to the returned convention builder, which covers the entire surface at once:

  ```csharp
  app.MapAgentDevUI("/dev-ui").RequireAuthorization("DevUiPolicy");
  ```

- **Never expose an unsecured mapping beyond localhost.** The UI lets anyone who can reach it converse with your agents — and through them, any tools those agents can call.
- Conversation history lives in **host memory** (`IMemoryCache`, sliding idle expiration — 30 minutes by default via `AgentDevUIOptions.ConversationIdleTimeout`). Nothing is persisted to disk by the package, but be aware that chat content shares the host process's memory and lifetime.
- The package depends only on `Microsoft.Agents.AI.Abstractions` plus the ASP.NET Core framework reference; it makes no outbound network calls of its own.

## Supported versions

The project is pre-1.0 and developed on a rolling basis; security fixes land on the default branch only. The `NetAgentDevUI` package is currently **0.1.0 (pre-release)** — expect fixes to ship as new package versions cut from `main` rather than as patches to old versions.

| Version | Supported |
| --- | --- |
| Latest `main` (and packages cut from it) | ✅ |
| Anything older | ❌ — please update to the latest `main` / package version |

## Reporting a vulnerability

Please **do not open a public issue** for security vulnerabilities.

Report privately via GitHub's [private vulnerability reporting](https://docs.github.com/en/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability): on the repository page, go to the **Security** tab → **Report a vulnerability**.

Please include:

- A description of the vulnerability and its **impact** (what an attacker gains).
- **Steps to reproduce** — a minimal proof of concept if possible (affected endpoint/component, request payloads, configuration required).
- Whether it affects the standalone app, the NuGet package, or both.
- The commit/branch (or package version) you tested against and your environment (OS, .NET/Node versions).
- Any suggested remediation, if you have one.

Never include real API keys or credentials in a report — redact them.

## Disclosure process

1. **Acknowledgment** — you'll receive a response within **5 business days** confirming receipt.
2. **Assessment** — we'll validate the report, assess severity, and keep you informed of progress through the advisory thread.
3. **Fix** — we aim to fix confirmed vulnerabilities within **90 days** (usually much sooner for a project this size), landing on `main` and noted in `CHANGELOG.md` under *Security*. Fixes affecting the NuGet package ship as a new package version.
4. **Coordinated disclosure** — once a fix is available, we'll publish a GitHub Security Advisory crediting you (unless you prefer to remain anonymous). Please don't disclose publicly before the fix ships; we'll work with you on timing if you have a disclosure deadline.

## Secrets

- **Never commit** API keys, tokens, or connection strings.
- Real secrets belong in environment variables (e.g. `AZUREAI__APIKEY`, `SEARCH__BRAVE__APIKEY`, `KNOWLEDGEBASE__AZUREAISEARCH__APIKEY`) or the gitignored local files `backend/appsettings.Development.json` / `frontend/.env.development`. Only the `*.Example` / `.env.example` templates are tracked.
- If a secret ever lands in a commit — even a later-deleted one — treat it as leaked and **rotate it at the provider immediately**.
- The backend masks all key material before returning configuration via `GET /api/settings`; keep it that way when contributing.
- The sample host (`samples/MinimalMafHost/`) and the middleware package run with **zero secrets by design** — keep new samples and tests that way too.
