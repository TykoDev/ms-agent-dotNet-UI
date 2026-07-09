# NetAgentDevUI Documentation

Welcome to the documentation for **NetAgentDevUI** (ms-agentsFramework / myDotNet) — a development UI and playground for building, testing, and running AI agents on the [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) (`Microsoft.Agents.AI`), with an ASP.NET Core backend, a Vue 3 frontend, and a minimal CLI quickstart.

It ships in **two delivery options** from one repo:

- **Option A — Standalone dev app**: run `backend/` + `frontend/` locally for the full feature set (agent CRUD, tools, workflows, executors, settings). The Getting Started tutorials below cover this path.
- **Option B — NuGet drop-in (`NetAgentDevUI`)**: embed the dev UI into your own ASP.NET Core host that already registers Microsoft Agent Framework agents — two lines of code, SPA included. See [Embedding the Dev UI](guides/embedding-dev-ui.md).

This documentation follows the [Diátaxis](https://diataxis.fr/) model: **tutorials** to learn by doing, **how-to guides** to solve specific problems, **explanations** to understand the design, and **reference** material for quick lookups.

## 🧭 Where to start

| I want to… | Go to |
| --- | --- |
| Install and run the project for the first time | [Getting Started](getting-started/01-installation.md) |
| Configure Azure AI, web search, or knowledge base keys | [Configuration](getting-started/02-configuration.md) |
| Set up a full development environment | [Local Development](getting-started/03-local-development.md) |
| Add the dev UI to my own Agent Framework host | [Embedding the Dev UI](guides/embedding-dev-ui.md) |
| Understand how the pieces fit together | [Architectural Overview](concepts/architectural-overview.md) |
| Look up an API endpoint | [API Endpoints Reference](reference/api-endpoints.md) |

## 📚 Tutorials (Getting Started)

Step-by-step lessons that take you from zero to a running system. Assumes minimal prior knowledge.

1. [Installation](getting-started/01-installation.md) — prerequisites, cloning, restoring, and building all three components.
2. [Configuration](getting-started/02-configuration.md) — enabling Azure AI chat, search providers, and the knowledge base.
3. [Local Development](getting-started/03-local-development.md) — the complete development environment: backend, frontend, debugging, and troubleshooting.

## 🛠️ How-To Guides

Goal-oriented recipes for specific, real-world tasks.

- [Run Tests](guides/run-tests.md) — verification workflow: builds, linting, and manual smoke tests.
- [Embedding the Dev UI](guides/embedding-dev-ui.md) — adopt the `NetAgentDevUI` NuGet package in your own ASP.NET Core host: install, options, auth, troubleshooting.
- [Deploying to Production](guides/deploying-to-production.md) — what must change before this dev tool could ever be exposed beyond localhost.
- [Setting Up Monitoring](guides/setting-up-monitoring.md) — wiring the built-in OpenTelemetry tracing to an exporter/collector.
- [Development Planning](guides/development-planning.md) — how features are evaluated, planned, reviewed, and declared done.

## 💡 Concepts (Explanation)

The *why* behind the design.

- [Architectural Overview](concepts/architectural-overview.md) — components, data flow, streaming chat pipeline, tool execution, and design decisions.
- [Security Model](concepts/security-model.md) — the local-tool threat model, secrets handling, and known limitations.

## 📖 Reference

Information-oriented material, structured for quick lookup.

- [API Endpoints](reference/api-endpoints.md) — every REST endpoint and the SignalR hub contract.
- [Data Model](reference/data-model.md) — all backend records/DTOs and frontend store shapes.
- [Environment Variables](reference/environment-variables.md) — every configuration key and environment variable.
- [Commands & Scripts](reference/commands-scripts.md) — all build, run, lint, and maintenance commands.
- [Dependencies](reference/dependencies.md) — NuGet and npm packages with versions and purposes.
- [Docker Reference](reference/docker-reference.md) — current container support status and a reference containerization recipe.

## 🗂️ Repository documentation map

| File | Purpose |
| --- | --- |
| [README.md](../README.md) | Project front door: overview, features, 5-minute quickstart |
| [AGENTS.md](../AGENTS.md) | Consolidated technical documentation and guidelines for AI agents/copilots |
| [CONTRIBUTING.md](../CONTRIBUTING.md) | How to contribute: setup, branching, PR process |
| [CONDUCT.md](../CONDUCT.md) | Community standards and expectations |
| [CHANGELOG.md](../CHANGELOG.md) | Notable changes per version (Keep a Changelog format) |
| [SECURITY.md](../SECURITY.md) | Vulnerability reporting and security posture |
| [LICENSE](../LICENSE) | MIT License |
