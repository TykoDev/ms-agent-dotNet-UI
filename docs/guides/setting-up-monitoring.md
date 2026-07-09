# How to Set Up Monitoring

**Goal:** turn the backend's built-in OpenTelemetry instrumentation into visible traces, and know where to look when something misbehaves.

## What's already wired up

`backend/Program.cs` registers OpenTelemetry with:

- **Resource**: service name `Backend`
- **Tracing**: ASP.NET Core instrumentation (inbound HTTP + SignalR negotiate) and `HttpClient` instrumentation (outbound calls to Azure AI, Bing/Brave, Azure AI Search, and workflow page fetches)
- **Sampler**: `AlwaysOnSampler` (every request traced — fine locally, reconsider under load)
- **Exporter: none** — spans are created but currently go nowhere. That is the gap this guide fills.

Package versions: `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http` — all `1.16.0`.

## Option 1: Console exporter (quickest sanity check)

```powershell
dotnet add backend/NetAgentDevUI.Backend.csproj package OpenTelemetry.Exporter.Console
```

In `backend/Program.cs`, extend the tracing builder:

```csharp
.WithTracing(tracing => tracing
    .AddAspNetCoreInstrumentation()
    .AddHttpClientInstrumentation()
    .SetSampler(new AlwaysOnSampler())
    .AddConsoleExporter())   // <-- add
```

Restart the backend and every request prints its spans to the console.

## Option 2: OTLP exporter + local collector UI (recommended)

Export via OTLP to any OpenTelemetry-compatible backend (Jaeger, Grafana Tempo, Aspire Dashboard, etc.):

```powershell
dotnet add backend/NetAgentDevUI.Backend.csproj package OpenTelemetry.Exporter.OpenTelemetryProtocol
```

```csharp
.WithTracing(tracing => tracing
    .AddAspNetCoreInstrumentation()
    .AddHttpClientInstrumentation()
    .SetSampler(new AlwaysOnSampler())
    .AddOtlpExporter())   // reads OTEL_EXPORTER_OTLP_ENDPOINT
```

Then run a local trace UI. The **.NET Aspire Dashboard** is a zero-config option:

```powershell
docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard:latest
```

Point the backend at it and run:

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
dotnet run --project backend/NetAgentDevUI.Backend.csproj
```

Open <http://localhost:18888> and send a chat message — you'll see the inbound `POST /api/chat/{agentId}` span and child `HttpClient` spans for the Azure AI call and any tool executions (Brave/Bing/Azure AI Search/page fetches).

## Option 3: Azure Monitor / Application Insights

```powershell
dotnet add backend/NetAgentDevUI.Backend.csproj package Azure.Monitor.OpenTelemetry.AspNetCore
```

```csharp
builder.Services.AddOpenTelemetry().UseAzureMonitor();
```

Set the connection string via `APPLICATIONINSIGHTS_CONNECTION_STRING`. This adds logs and metrics export alongside tracing.

## What to watch

| Signal | Where | Why it matters |
| --- | --- | --- |
| `POST /api/chat/{agentId}` span duration | traces | End-to-end chat latency; note the HTTP response is 202 immediately — streaming continues in a background task, so its outbound spans may outlive the request span |
| Outbound `HttpClient` spans to `*.openai.azure.com` / `*.services.ai.azure.com` | traces | Model latency and failures (429s, auth errors) |
| Outbound spans to `api.search.brave.com` / `api.bing.microsoft.com` / `*.search.windows.net` | traces | Tool-call health; providers fail soft (empty results), so traces are where failures actually show |
| Console log warnings from `WorkflowCatalogService` | logs | Skipped/corrupt catalog entries |
| SignalR connection lifecycle | frontend debug panel | The Playground's debug panel shows connect/reconnect/disconnect states client-side |

## Log levels

Adjust in `backend/appsettings.Development.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information",
      "Microsoft.AspNetCore.SignalR": "Debug"
    }
  }
}
```

`Microsoft.AspNetCore.SignalR: Debug` is the most useful escalation when diagnosing hub/group issues.

## Production notes

- Replace `AlwaysOnSampler` with a ratio-based sampler (e.g. `TraceIdRatioBasedSampler(0.1)`) under real traffic.
- Scrub or avoid recording prompt/response bodies in spans — chat content may be sensitive.
- Alert on: Azure AI non-2xx rates, chat span p95 latency, and backend restarts (which wipe in-memory agent/tool state).
