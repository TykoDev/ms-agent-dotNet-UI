# NetAgentDevUI — User Training Guide

Welcome to **NetAgentDevUI**, a local playground for building, testing, and running AI agents on the Microsoft Agents Framework. This guide teaches you how to use every screen, button, and workflow in the application, whether you have written a line of code or not.

> **In one sentence:** NetAgentDevUI is a web app where you create AI *agents*, give them *tools* and *workflows*, and chat with them in real time — all running on your own machine.

---

## Who this guide is for

- **New users** who just opened the app and want to know what everything does.
- **Product operators** who need to demonstrate, test, or configure agents.
- **Anyone** who wants a complete map of the interface without reading source code.

No programming knowledge is required to follow the core guides. Where a step needs a developer or a configuration file, it is clearly flagged with a 🛠️ marker.

---

## How this guide is organized

The documentation follows the path a new user naturally takes: understand the app, log in / open it, learn to navigate, then start doing real work.

### 🚀 Getting Started
Your first 15 minutes with the app.

| Guide | What it covers |
| --- | --- |
| [Overview](getting-started/01-overview.md) | What the application is, who it is for, and the value it delivers |
| [Account Setup & Access](getting-started/02-account-setup.md) | How to open the app, the (lack of) login, user roles, and enabling live AI |
| [Navigation & Layout](getting-started/03-navigation.md) | The sidebar, header, page shell, theming, and keyboard/accessibility notes |

### 🧭 User Flows
Step-by-step recipes for getting things done.

| Guide | What it covers |
| --- | --- |
| [Core Workflows](user-flows/core-workflows.md) | Chatting with an agent, creating an agent, registering a tool, exploring workflows, configuring providers |
| [Edge Cases & Secondary Features](user-flows/edge-cases.md) | Stopping a response, switching agents, editing built-ins, parallel search, theme changes, and more |

### 🗺️ UI/UX Reference
An exhaustive catalog of the interface.

| Guide | What it covers |
| --- | --- |
| [Pages Directory](ui-ux-reference/pages-directory.md) | Every page, its route, purpose, access level, and visual breakdown |
| [Actions & Buttons](ui-ux-reference/actions-buttons.md) | Every button, form, toggle, and modal, plus what it triggers |
| [Logic & Rules](ui-ux-reference/logic-rules.md) | Validation rules, enabled/disabled states, permissions, and behind-the-scenes logic |

### 🩺 Troubleshooting
When something does not work.

| Guide | What it covers |
| --- | --- |
| [Common Errors](troubleshooting/common-errors.md) | Every user-facing error message, why it appears, and how to resolve it |

---

## The 60-second orientation

When you open the app you land on the **Playground** — a chat screen. Down the **left edge** is a slim icon sidebar that switches between the areas of the app (up to five, depending on what your installation supports — see note 5 below):

| Icon | Area | What you do there |
| --- | --- | --- |
| ⑂ (branch) | **Workflows** | Browse and visualize multi-step agent pipelines |
| ▶ (play) | **Playground** | Chat with an agent and watch it respond live |
| 👥 (people) | **Agents** | Create and edit the agents you can chat with |
| 🔧 (wrench) | **Tools** | Register and enable the capabilities agents can call |
| ⚙️ (gear) | **Settings** | Inspect the environment and choose tool providers |

Across the **top** is a header showing the current page name, a **theme toggle** (dark/light), a **text-size toggle**, and a **help** link.

That's the whole app. The rest of this guide fills in the detail.

---

## Important things to know before you start

1. **It runs on your machine.** The app is a local development tool. The web UI is served at `http://localhost:5173` and talks to a backend at `http://localhost:5158`.
2. **There is no login.** Anyone who can open the page has full access. See [Account Setup](getting-started/02-account-setup.md).
3. **Chat needs a one-time setup to give real answers.** Out of the box, sending a message returns friendly *setup guidance* instead of an AI reply until an Azure AI endpoint is connected. Everything else (creating agents, tools, and workflows) works immediately.
4. **Your data lives in memory.** Agents, tools, and workflows you create are held in the running backend. Restarting the backend resets them to the shipped defaults. See [Logic & Rules](ui-ux-reference/logic-rules.md#data-persistence).
5. **The app comes in two flavors, and the UI adapts.** Besides the full standalone dev app described above, the same UI can be **embedded into a team's own server** (via the `NetAgentDevUI` package). At startup the app asks the server which features it supports and **hides the sidebar sections it doesn't** — on such minimal hosts you may see only the Playground and a read-only Agents view. Everything in this guide about Tools, Workflows, and Settings applies to the full standalone app.

Ready? Start with the [Overview](getting-started/01-overview.md).
