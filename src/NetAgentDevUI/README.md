# NetAgentDevUI

A **drop-in developer UI for Microsoft Agent Framework hosts**. If your ASP.NET Core app registers
`AIAgent`s (Microsoft.Agents.AI), this package gives you a streaming chat playground for them —
SPA included, embedded in the assembly — with two lines of code.

## Quickstart

```csharp
var builder = WebApplication.CreateBuilder(args);

// Your existing Microsoft Agent Framework agents (keyed AIAgent services are auto-discovered):
builder.Services.AddKeyedSingleton<AIAgent>("pirate", (sp, _) =>
    new ChatClientAgent(chatClient, instructions: "You are a pirate.", name: "Pirate"));

builder.Services.AddAgentDevUI();

var app = builder.Build();
app.MapAgentDevUI("/dev-ui");   // UI + api + SignalR hub, all under /dev-ui
app.Run();
```

Open `https://localhost:<port>/dev-ui` — your registered agents appear in the playground with
real-time token streaming, tool-call visibility, and per-conversation stop.

## What gets mapped

| Route | What |
| --- | --- |
| `{prefix}/` | Embedded SPA (Vue 3), served with an injected `<base href>` so any prefix works |
| `{prefix}/api/agents` | Your agents (auto-discovered keyed `AIAgent`s + explicit registrations) |
| `{prefix}/api/capabilities` | Feature discovery — the SPA hides sections your host doesn't enable |
| `{prefix}/api/chat/{agentId}` | Start a streaming turn (202; deltas arrive over SignalR) |
| `{prefix}/api/chat/{conversationId}/stop` | Cancel an in-flight turn |
| `{prefix}/chathub` | SignalR hub (`ReceiveMessageUpdate` deltas) |

## Options

```csharp
builder.Services.AddAgentDevUI(ui =>
{
    ui.AutoDiscoverAgents = true;                       // keyed AIAgent services (default)
    ui.AddAgent(myAgent, id: "support");                // or explicit instances/factories
    ui.ConversationIdleTimeout = TimeSpan.FromMinutes(30);
    ui.InlineToolEventsAsText = false;                  // structured toolCall/toolResult deltas
});
```

Multi-turn context is handled with framework `AgentSession`s, cached per conversation id with a
sliding idle timeout.

## Securing it

The package ships no authentication. Attach your own policy to the whole surface (UI, API, hub):

```csharp
app.MapAgentDevUI("/dev-ui").RequireAuthorization("DevUiPolicy");
```

Never expose an unsecured mapping beyond localhost.

## Replacing the agent source

Implement `IDevUIAgentSource` and register it before `AddAgentDevUI()` to surface agents from
anywhere (remote catalogs, other frameworks). The default source is the Microsoft Agent Framework
adapter.
