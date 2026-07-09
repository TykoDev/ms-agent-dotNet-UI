# Frontend Pages Directory

A complete map of every page in NetAgentDevUI: its route, purpose, who can access it, what it looks like, its key elements, and how it changes based on data.

## Page catalog

All pages are part of a single-page application served from `http://localhost:5173`. Because the app has **no authentication**, every page is accessible to any local user — the "Access Level" column is included for completeness and reflects that there are no restricted areas.

| Page Name | URL / Route | Purpose | Access Level |
| --- | --- | --- | --- |
| **Home (redirect)** | `/` | Immediately forwards to the Playground | All users |
| **Playground** | `/playground` | Live streaming chat with a selected agent, plus a debug/telemetry panel | All users |
| **Workflows** | `/workflows` | Browse, visualize, edit, and save multi-step agent workflows | All users |
| **Agents** | `/agents` | Create, view, and edit agents | All users |
| **Tools** | `/tools` | Browse, enable/disable, and register tools | All users |
| **Settings** | `/settings` | Inspect environment/config and choose tool providers | All users |

There are **no other routes**. Any unknown path falls back to the app shell; navigation is always via the sidebar. The header title reflects the current route (e.g., "playground", "agents").

> **Capability-driven visibility:** at startup the app asks the server which features it supports. On **minimal hosts** (the UI embedded in a team's own server), unsupported pages — typically Tools, Workflows, and Settings — are hidden from the sidebar and their routes redirect away; the Agents page becomes **read-only**. The full standalone dev app shows everything below. See [Navigation → Visibility logic](../getting-started/03-navigation.md#visibility-logic).

---

## Page breakdowns

### 1. Playground (`/playground`)

**Purpose:** The main workspace — hold a real-time conversation with an agent and observe what the system does.

**Visual description:** A two-panel layout. The **left/main panel** is the chat: a header with the agent selector and action buttons, a scrolling message area in the middle, and a message-composer footer at the bottom. The **right panel** (or below, on narrow screens) is the **Logs & Telemetry** debug console.

**Key elements:**
- **Header:** Title *"Realtime playground"*, a subtitle, and the selected agent's description. On the right: the **Agent** dropdown, a **Reset** button, and a **Stop** button.
- **Message area:** Chat bubbles — **user messages right-aligned in blue**, **agent messages left-aligned in grey**. A *"streaming…"* tag appears on an agent message while it is being written. When the agent uses a tool, a **tool-activity chip** appears in the transcript: a small pill labeled `tool: <name>` with a running (pulsing "…") or done (green ✓) indicator. **Click the chip to expand it** and inspect the call's **Arguments** and (once finished) **Result** as formatted JSON; click again to collapse.
- **Composer footer:** An error banner (only when there is an error), a multi-line **text box**, a **Status** line, and the **Send** button.
- **Debug panel:** Header with *"Logs & Telemetry"* title and a connection-state badge; **Clear** and **collapse** buttons; a scrolling, color-coded log list.

**State changes:**
- **No agents configured:** An amber warning *"No agents are configured yet…"* appears and the composer is effectively disabled (Send stays greyed out).
- **Empty conversation:** A prompt invites you to *"Send a prompt to begin a new conversation."*
- **While generating:** The Status line shows *"generating…"*, the agent bubble shows *"streaming…"*, the **Stop** button becomes active, and **Send** is disabled.
- **Connection states:** The debug badge and Status line change between disconnected / connecting / connected / reconnecting / error.
- **Error:** A red banner shows the error text above the composer.

**Related flows:** [Chat with an agent](../user-flows/core-workflows.md#workflow-1-chat-with-an-agent), [Managing an in-progress conversation](../user-flows/edge-cases.md#managing-an-in-progress-conversation).

---

### 2. Agents (`/agents`)

**Purpose:** Manage the roster of agents you can chat with.

**Visual description:** A header row with a title and **Create Agent** button; a **Registered Agents** card grid; a short **"Create Agents"** how-to list; and two modal dialogs (create and view/edit) that overlay the page when opened.

> **Read-only hosts:** on servers that don't support agent editing (minimal embedded hosts), the subtitle reads *"Agents hosted by the backend runtime (read-only)"*, the **Create Agent** button and how-to panel are hidden, and the configuration dialog opens with its fields disabled (**Close** instead of Cancel/Save).

**Key elements:**
- **Create Agent button** (top-right) — opens the creation dialog. Hidden on read-only hosts.
- **Registered Agents section** — a **Refresh** button and a responsive grid of **agent cards**. Each card shows: name, ID, a **runtime badge** (e.g., "maf" — the Microsoft Agent Framework runtime), description, system instructions, **tool tags**, and the temperature value.
- **Agent card** — clickable; opens the **Agent Configuration** (view/edit) modal.
- **Create Agent modal** — fields for ID, Name, Runtime, Temperature (slider), System Instructions, Tools (tags + picker), Workflows (tags + picker); **Cancel** and **Create Agent** buttons.
- **Agent Configuration modal** — same fields (ID locked, temperature as a number 0–2); **Cancel** and **Save** buttons.
- **"Create Agents" help panel** — a numbered list explaining the process.

**State changes:**
- **Loading:** *"Loading agents…"*.
- **Error:** A red error message.
- **Empty:** *"No agents have been registered yet. Configure sample agents in Program.cs or create a new agent below."*
- **Populated:** The card grid, 3–4 columns wide depending on window size.
- **Validation:** Inside the create modal, a red *"Agent id and name are required."* appears if you submit incomplete data. Submit buttons show *"Creating…"* / *"Saving…"* while working.

**Related flows:** [Create an agent](../user-flows/core-workflows.md#workflow-2-create-a-new-agent), [Edit an agent](../user-flows/core-workflows.md#workflow-3-view-and-edit-an-existing-agent).

---

### 3. Tools (`/tools`)

**Purpose:** Manage the catalog of capabilities agents can call.

**Visual description:** A header row with **Refresh** and **Register Tool** buttons; a collapsible **registration form** (hidden until you click Register Tool); an **Available tools** section showing counts and a card grid; a **"How to create a tool"** collapsible; and a **Tool Configuration** modal for editing individual tools.

**Key elements:**
- **Refresh button** — reloads the catalog.
- **Register Tool button** — reveals the registration form.
- **Registration form** — Tool ID, Display name, Category, Capability, Provider, Timeout, Description, JSON schema, and repeatable **Metadata** key/value rows; **Register Tool**, **Reset**, and **Cancel**.
- **Available tools** — a summary (*"N definitions", "N enabled"*) and a grid of **tool cards**. Each card shows: a category badge, an **Enabled/Disabled** status badge, name, description, metadata badges, the tool **ID** (click-to-select), and an **Enabled** checkbox.
- **Tool card** — clickable; opens the **Tool Configuration** modal (Name, Description, Enabled, Save/Cancel).
- **"How to create a tool"** — an expandable numbered guide.

**State changes:**
- **Loading:** *"Loading catalog…"*.
- **Error:** A red panel *"Unable to load tools"* with a **Try again** button.
- **Empty:** *"No tools have been configured yet…"*.
- **Populated:** The **Runtime tools** grid with per-tool enable toggles.
- **Enabled/Disabled:** Each card's badge and the header "enabled" count reflect the current state.

**Related flows:** [Register a tool](../user-flows/core-workflows.md#workflow-4-register-a-custom-tool), [Enable/disable a tool](../user-flows/core-workflows.md#workflow-5-enable-or-disable-a-tool), [Editing built-in vs custom tools](../user-flows/edge-cases.md#editing-built-in-vs-custom-tools).

---

### 4. Workflows (`/workflows`)

**Purpose:** Explore multi-step agent recipes, preview their diagrams, and author new ones.

**Visual description:** A header row with **Refresh from template** and **Create Workflow** buttons; a two-column body — the **Workflow Catalog** on the left and the **Workflow Visualizer** on the right.

**Key elements:**
- **Workflow Catalog (left):** A **Refresh** button and templates grouped into **collapsible categories** (each header shows a count). Each **template card** shows name, a source-type badge (yaml/csharp), description, source path, and tags. Clicking a card loads it into the visualizer.
- **Workflow Visualizer (right):** A **workflow-id** text field and a **Render** button; the selected template's metadata; a **Mermaid Diagram** editable text box with a **rendered diagram** beneath it; and a **Definition** editable text box (YAML or C#).
- **Create Workflow button** (top-right) — saves the current diagram + definition as a new workflow.

**State changes:**
- **Catalog loading:** *"Loading workflow templates…"*.
- **Catalog error / empty:** A red message, or guidance to add workflow files.
- **No selection:** *"Select a template to load its diagram and definition."*
- **Preview loading:** The Render/refresh buttons show *"Loading…"*.
- **Render error:** A red note if the diagram source is missing or invalid.
- **Create feedback:** Red validation messages, or a green *"Workflow "<name>" saved."* on success. The **Create Workflow** button is disabled until both a diagram and definition exist.

**Related flows:** [Explore a workflow](../user-flows/core-workflows.md#workflow-6-explore-and-visualize-a-workflow), [Create a workflow](../user-flows/core-workflows.md#workflow-7-create-save-a-new-workflow).

---

### 5. Settings (`/settings`)

**Purpose:** Inspect how the system is configured and choose which providers power each tool. Doubles as the app's system-summary dashboard.

**Visual description:** Three stacked, collapsible panels — **Tool Executors**, **Environment Variables**, and **Environment** — plus a **detail drawer** that appears when you click a count tile.

**Key elements:**
- **Tool Executors panel:** One card per configurable tool (search, knowledge-base) with a **Mode** dropdown (Single/Parallel), **provider checkboxes**, and a **Save** button. A **Refresh** control in the header.
- **Environment Variables panel:** A grid of configuration entries (name, source, value). **Secrets are masked**; missing values show **—**.
- **Environment panel:** Cards for **Backend base URL**, **Frontend build**, **Model endpoint** (Configured / Not configured, with endpoint · model when configured), and **Snapshot Generated** time; plus three clickable **count tiles** — **Agents**, **Workflows**, **Tools**.
- **Detail drawer:** Opens below when a count tile is clicked, listing the individual agents/tools/workflows; closes with **✕**.

**State changes:**
- **Loading:** *"Fetching environment summary…"*.
- **Error:** A red message.
- **No executors:** *"No executor configurations available."*
- **Model endpoint configured vs. not:** The Model endpoint card reads **Configured** (with endpoint · model) or **Not configured**.
- **Detail open/closed:** The drawer toggles per selected tile.

**Related flows:** [Choose a provider](../user-flows/core-workflows.md#workflow-8-choose-which-provider-powers-a-tool), [Exploring the environment summary](../user-flows/edge-cases.md#exploring-the-environment-summary-in-depth).

---

## Cross-page components

Two UI components appear consistently across pages:

- **The application shell** (sidebar + header) — present on every page. Documented in [Navigation & Layout](../getting-started/03-navigation.md).
- **Modal dialogs** — used on the Agents and Tools pages for create/edit. They overlay a dimmed backdrop, are closed with **✕** or **Cancel**, and validate input before saving. Documented in [Actions & Buttons → Interactive components](actions-buttons.md#interactive-components).
