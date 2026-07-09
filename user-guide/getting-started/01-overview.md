# Overview — What NetAgentDevUI Is

## In plain language

NetAgentDevUI is a **web-based playground for AI agents**. Think of an "agent" as a configurable chatbot with a personality, a set of skills (called **tools**), and optional multi-step recipes (called **workflows**). This application lets you:

- **Create** agents and describe how they should behave.
- **Give** them tools such as web search or a calculator.
- **Chat** with them and watch their answers stream in word by word, in real time.
- **Inspect** everything the system is doing through a live log panel and an environment dashboard.

It is designed for people **exploring the [Microsoft Agent Framework](https://github.com/microsoft/agent-framework)** — a Microsoft toolkit for building AI agents in .NET — who want a friendly interface instead of writing and running code for every experiment. Under the hood, chat runs on that real framework.

The app is delivered **two ways**, and both look the same in the browser:

- **Standalone dev app** — the full experience this guide documents: everything below is available.
- **Embedded in a team's own server** — developers can drop the same UI into their existing application. On those hosts the app automatically shows **only the features that server supports** (often just the Playground and a read-only Agents view; see [Navigation](03-navigation.md#visibility-logic)).

## The core value

| If you want to… | NetAgentDevUI gives you… |
| --- | --- |
| Try out an AI agent idea quickly | A ready-to-use chat playground with streaming responses |
| Shape an agent's personality and settings | A visual agent editor (instructions, creativity level, tools) |
| See what capabilities an agent can use | A tool catalog you can enable, disable, and extend |
| Understand a multi-step agent process | A workflow catalog with diagrams rendered in your browser |
| Confirm how the system is configured | A settings/environment view with everything (secrets safely masked) |
| Watch what happens under the hood | A live "Logs & Telemetry" debug panel next to the chat |

## What makes it approachable

- **Works out of the box.** You can open it and start creating agents, tools, and workflows with **zero configuration**. No account, no API keys, no cloud setup required to explore the interface.
- **Real answers are one step away.** To get genuine AI replies in chat, a developer connects an Azure AI endpoint once (see [Account Setup](02-account-setup.md#enabling-live-ai-chat)). Until then, the chat politely explains what to configure.
- **Transparent by design.** The Settings page shows exactly what the backend sees, and the Playground's debug panel logs every step of a conversation.

## The five areas of the app

The app is divided into five screens, reachable from the icon sidebar on the left:

1. **Playground** — the home screen. Chat with a selected agent; responses stream live. A debug panel shows logs and connection status.
2. **Agents** — create, view, and edit agents. Each agent has an ID, a name, a description, system instructions, a creativity (temperature) setting, and assigned tools and workflows.
3. **Tools** — the catalog of capabilities agents can call (e.g., Bing/Brave web search, a calculator, a knowledge-base lookup, a workflow runner, and a results formatter). You can enable/disable each one and register your own.
4. **Workflows** — a library of multi-step agent "recipes." Select a template to read its definition (YAML or C#) and see an auto-generated flow diagram. You can also author and save new ones.
5. **Settings** — an environment dashboard. Choose which providers power each tool (e.g., Bing vs. Brave), inspect configuration values (secrets masked), and see counts of agents, tools, and workflows.

Each of these is documented in full in the [Pages Directory](../ui-ux-reference/pages-directory.md).

## What ships in the box

When you first open the app, it is **not empty** — it comes pre-loaded so you have something to explore:

- **1 sample agent** — *Jack Sparrow*, a pirate-themed agent that already has web search and a workflow attached.
- **6 built-in tools** — Bing Web Search, Brave Web Search, Calculator, Knowledge Base Lookup, Run Workflow, and Format Web Results (plus a few sample function entries).
- **8 workflow templates** — ranging from a simple two-agent pipeline to a deep-research orchestrator, in both YAML and C# form.

## What it is *not*

- It is **not a production application.** It is a localhost development tool with **no authentication** and plain HTTP. Do not expose it to the public internet.
- It is **not a database-backed system.** Agents, tools, and workflows you create live in memory and reset when the backend restarts.
- It is **not a cloud service.** Everything runs on your own computer.

## Next steps

- Learn how to open the app and (optionally) enable live AI in [Account Setup & Access](02-account-setup.md).
- Learn to move around the interface in [Navigation & Layout](03-navigation.md).
- Jump straight into doing things in [Core Workflows](../user-flows/core-workflows.md).
