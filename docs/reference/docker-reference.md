# Docker Configuration Reference

## Current status

> **The project ships no Docker configuration.** There is no `Dockerfile`, no `docker-compose.yml`, and no container registry image. Local development runs the backend and frontend directly on the host (see [Local Development](../getting-started/03-local-development.md)), which is the supported path.
>
> Nothing below is required to use the project. This page exists to (a) record that status authoritatively, and (b) provide a **reference recipe** for contributors who want to containerize it — the recipe reflects the project's real ports, env vars, and build steps but is not itself shipped or covered by the local verification.

## Why there's no Docker setup (yet)

- The app has **no infrastructure dependencies** — no database, no cache, no queue. The only state is in-memory plus a writable `samples/workflows/` folder, so `docker compose` would orchestrate exactly two processes that already start with one command each.
- The tool is **localhost-scoped and unauthenticated**; packaging it as an image invites running it somewhere it isn't safe yet (see [Security Model](../concepts/security-model.md)).

Containerization becomes worthwhile alongside the [production hardening work](../guides/deploying-to-production.md) (auth, persistence, TLS).

---

## Reference recipe (unofficial)

### Prerequisites

| Requirement | Version |
| --- | --- |
| Docker Engine / Docker Desktop | 24+ (any version with BuildKit and Compose v2) |
| Resources | ~2 GB RAM, ~2 GB disk for images; no GPU needed |

### Proposed services

| Service | Image | Ports | Purpose | Volumes |
| --- | --- | --- | --- | --- |
| backend | custom build (`mcr.microsoft.com/dotnet/aspnet:10.0` runtime) | 5158 | API + SignalR hub | `workflows_data` → `/app/samples/workflows` |
| frontend | custom build (nginx serving `dist/`) | 5173 → 80 | Static SPA | — |

### Backend Dockerfile (multi-stage)

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/NetAgentDevUI.Backend.csproj backend/
RUN dotnet restore backend/NetAgentDevUI.Backend.csproj
COPY backend/ backend/
RUN dotnet publish backend/NetAgentDevUI.Backend.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
# samples/ is included by the publish step; the app writes new workflows here
VOLUME /app/samples/workflows
ENV ASPNETCORE_URLS=http://0.0.0.0:5158
EXPOSE 5158
ENTRYPOINT ["dotnet", "NetAgentDevUI.Backend.dll"]
```

The two-stage build keeps the runtime image small (aspnet runtime only, no SDK).

### Frontend Dockerfile (multi-stage)

```dockerfile
FROM node:22-alpine AS build
WORKDIR /app
RUN corepack enable
COPY frontend/package.json frontend/pnpm-lock.yaml frontend/pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY frontend/ .
ARG VITE_API_BASE=http://localhost:5158
ENV VITE_API_BASE=$VITE_API_BASE
RUN pnpm build

FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
# SPA fallback: route unknown paths to index.html (vue-router web history)
RUN printf 'server { listen 80; root /usr/share/nginx/html; location / { try_files $uri $uri/ /index.html; } }' \
    > /etc/nginx/conf.d/default.conf
EXPOSE 80
```

> `VITE_API_BASE` is **baked in at build time** — rebuild the image to change it.

### docker-compose.yml

```yaml
services:
  backend:
    build:
      context: .
      dockerfile: backend.Dockerfile
    ports:
      - "5158:5158"          # bind "127.0.0.1:5158:5158" to stay localhost-only
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      AZUREAI__ENABLED: "false"        # set true + keys below to enable chat
      AZUREAI__ENDPOINT: ""
      AZUREAI__APIKEY: ""
      AZUREAI__MODEL: ""
      SEARCH__BRAVE__APIKEY: ""
      SEARCH__BING__APIKEY: ""
      KNOWLEDGEBASE__AZUREAISEARCH__ENDPOINT: ""
      KNOWLEDGEBASE__AZUREAISEARCH__APIKEY: ""
      KNOWLEDGEBASE__AZUREAISEARCH__INDEX: ""
    volumes:
      - workflows_data:/app/samples/workflows
    healthcheck:
      test: ["CMD", "wget", "-qO-", "http://localhost:5158/api/settings"]
      interval: 30s
      timeout: 5s
      retries: 3

  frontend:
    build:
      context: .
      dockerfile: frontend.Dockerfile
      args:
        VITE_API_BASE: http://localhost:5158
    ports:
      - "5173:80"
    depends_on:
      - backend

volumes:
  workflows_data:
```

### Environment variables for Docker

All backend variables are the standard ones from the [Environment Variables Reference](environment-variables.md) — none are Docker-specific. Required vs optional is unchanged: everything is optional until `AZUREAI__ENABLED=true`, which then requires endpoint/key/model. Pass secrets via an env file kept out of git (`docker compose --env-file`), not inline in the compose file.

**CORS caveat:** the backend allows origins `http://localhost:5173` / `http://127.0.0.1:5173` only. The mapping above (`5173:80`) keeps the browser origin correct; publish the frontend on any other host/port and the API calls will be CORS-blocked until you change `DevCors` in `backend/Program.cs`.

### Volume mounts

| Volume | Mount point | Purpose |
| --- | --- | --- |
| `workflows_data` | `/app/samples/workflows` | The only writable state: workflow `catalog.json`, `definitions/`, `diagrams/`. Persists workflows created via the UI/API across container restarts. |

Agent/tool/executor state is in-memory and is lost on container restart regardless of volumes (by design).

### Network configuration

- Compose's default bridge network suffices; the frontend never talks to the backend server-side (the *browser* does), so no inter-container hostname wiring is needed for the SPA.
- Port map: backend `5158:5158`, frontend `5173:80`. Keep host bindings on `127.0.0.1` unless the hardening checklist is done.

### Common operations

```bash
docker compose up -d --build     # build and start
docker compose logs -f backend   # follow backend logs
docker compose exec backend sh   # shell into the backend container
docker compose down              # stop (keeps workflow volume)
docker compose down -v           # stop and delete workflow data
```

### Data persistence and backup

Back up workflows by archiving the volume:

```bash
docker run --rm -v workflows_data:/data -v "$PWD:/backup" alpine tar czf /backup/workflows-backup.tgz -C /data .
```

Restore by extracting into the same mount.

### Production considerations

Everything in [Deploying to Production](../guides/deploying-to-production.md) applies unchanged — containers don't fix the missing auth/TLS. Additionally: run as a non-root user (`USER app` in the .NET 10 base image), set memory/CPU limits (`deploy.resources` or `--memory`/`--cpus`), inject secrets via your orchestrator's secret store rather than environment blocks, and keep the healthcheck (`/api/settings`) wired into your orchestrator's liveness probes.
