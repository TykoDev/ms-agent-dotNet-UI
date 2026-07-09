# Actions & Buttons Catalog

An exhaustive list of every interactive element in NetAgentDevUI — what it is, where it lives, what it does when you use it, and the feedback you get. Organized by global controls first, then page by page.

Legend: **[API]** = triggers a backend request · **[Local]** = affects only the browser/UI · **[Modal]** = opens a dialog · **[Realtime]** = uses the live streaming connection.

---

## Global actions (available on every page)

These live in the top **header** and left **sidebar** and are present no matter which page you are on.

| Action | Location | Function / Logic | Feedback |
| --- | --- | --- | --- |
| **Logo / Home** | Top of sidebar | **[Local]** Navigates to `/`, which redirects to the Playground | Playground loads |
| **Workflows nav** | Sidebar (branch icon) | **[Local]** Navigates to `/workflows` | Icon highlights blue; Workflows page loads |
| **Playground nav** | Sidebar (play icon) | **[Local]** Navigates to `/playground` | Icon highlights blue; Playground loads |
| **Agents nav** | Sidebar (people icon) | **[Local]** Navigates to `/agents` | Icon highlights blue; Agents page loads |
| **Tools nav** | Sidebar (wrench icon) | **[Local]** Navigates to `/tools` | Icon highlights blue; Tools page loads |
| **Settings nav** | Sidebar (gear icon) | **[Local]** Navigates to `/settings` | Icon highlights blue; Settings page loads |
| **Theme toggle** | Header, right | **[Local]** Switches dark ⇄ light and saves the choice in the browser | Icon flips (moon/sun); colors change instantly; tooltip describes next state |
| **Text-size toggle** | Header, right | **[Local]** Switches normal ⇄ small content size and saves it | Icon flips (**A**/**a**); text density changes instantly |
| **Help** | Header, right (? icon) | **[Local]** Opens the Microsoft Agents Framework GitHub docs in a **new tab** | A new browser tab opens |

> There is **no global search, no logout, and no notifications** — the app has no accounts and no cross-page search.
>
> On **minimal hosts** (the UI embedded in a team's own server), nav icons for unsupported sections — typically Workflows, Tools, and Settings — are hidden; see [Navigation → Visibility logic](../getting-started/03-navigation.md#visibility-logic).

---

## Playground page actions

### Chat controls (header of the chat panel)

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Agent selector** | Chat header, right | **[API/Local]** Chooses which agent responds. Selecting a different agent **resets the conversation** and reconnects. | Dropdown updates; log notes *"Switched agent to <name>."* Disabled when no agents exist. |
| **Reset** | Chat header (circular arrow) | **[Realtime]** Clears the message history, starts a brand-new conversation, and reconnects | Messages clear; log notes *"Conversation reset."* Disabled when no agents. |
| **Stop** | Chat header (amber square) | **[API]** Cancels the response currently being generated (`POST /api/chat/{conversationId}/stop`) | Log notes *"Stop requested."*; generation halts. **Only enabled while streaming.** On failure, an error is logged. |

### Composer (footer of the chat panel)

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Message text box** | Composer | **[Local]** Where you type. **Shift+Enter sends**; **Enter adds a newline**. | Grows to multiple lines |
| **Send** | Composer, right (arrow) | **[API/Realtime]** Validates input, posts your message (`POST /api/chat/{agentId}`), and streams the reply back over the live connection | Your blue bubble appears; the agent's grey bubble streams in; Status shows *"generating…"*. **Disabled** unless a non-empty message is typed, an agent is selected, and the app is connected and not already streaming. |

### Transcript (message area)

| Action | Location | Function / Logic | Feedback |
| --- | --- | --- | --- |
| **Tool-activity chip** | In the transcript, where the agent called a tool | **[Local]** Expands/collapses the details of that tool call | Chip shows `tool: <name>` with a pulsing **…** while running and a green **✓** when done; expanded view reveals the call's **Arguments** and **Result** as formatted JSON |

### Debug panel (Logs & Telemetry)

| Action | Location | Function / Logic | Feedback |
| --- | --- | --- | --- |
| **Clear** | Debug panel header | **[Local]** Empties the log list | List clears; connection badge unaffected |
| **Collapse/expand** | Debug panel header (chevron) | **[Local]** Hides or shows the log list | List folds/unfolds; header stays visible |

---

## Agents page actions

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Create Agent** | Page header, top-right | **[Modal]** Opens the "Create Agent" dialog | Dialog appears over the page |
| **Refresh** | Registered Agents header | **[API]** Re-fetches the agent list (`GET /api/agents`) | List reloads; disabled while loading |
| **Agent card** | Registered Agents grid | **[Modal]** Opens the "Agent Configuration" view/edit dialog for that agent | Dialog appears pre-filled |

### Create Agent dialog

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Agent ID / Display Name / Runtime / Temperature / System Instructions** | Dialog body | **[Local]** Capture the new agent's configuration. Temperature is a **slider (0–1)**. | Values update live |
| **Tools tag input** | Dialog body | **[Local]** Type + **Enter/comma** to add a tool tag; **×** removes one | Tags appear/disappear |
| **Pick from enabled tools** | Dialog body | **[Local]** Multi-select that adds chosen enabled tools as tags | Selected tools become tags |
| **Workflows tag input / picker** | Dialog body | **[Local]** Same pattern as tools, for workflows | Tags appear/disappear |
| **Create Agent (submit)** | Dialog footer | **[API]** Validates, then creates/updates the agent (`POST /api/agents`) | On success: dialog closes, card appears, Playground list refreshes. On missing ID/Name: red *"Agent id and name are required."* Button shows *"Creating…"* while working. |
| **Cancel / ✕** | Dialog footer / corner | **[Local]** Closes without saving and clears the form | Dialog closes |

### Agent Configuration (view/edit) dialog

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Agent Id** | Dialog body | **[Local]** Shown but **disabled** — the ID cannot be changed | Read-only |
| **Display Name / Runtime / Temperature / Description / System Instructions** | Dialog body | **[Local]** Edit the agent. Temperature here is a **number field (0–2)**. | Values update live |
| **Tools / Workflows (tags + pickers)** | Dialog body | **[Local]** Same controls as the create dialog | Tags update |
| **Save** | Dialog footer | **[API]** Saves changes (`POST /api/agents` upsert), reloads the list and Playground | Dialog closes; card updates. Button shows *"Saving…"* while working. |
| **Cancel / ✕** | Dialog footer / corner | **[Local]** Discards changes and closes | Dialog closes |

---

## Tools page actions

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Refresh** | Page header | **[API]** Re-fetches the tool catalog (`GET /api/tools`) | List reloads; shows *"Refreshing…"* while loading |
| **Register Tool** | Page header | **[Local]** Reveals the "Register a custom tool" form | Form expands at top of page |
| **Try again** | Error panel | **[API]** Retries loading the catalog after a failure | Re-attempts the fetch |
| **Enabled checkbox** | On each tool card | **[API]** Immediately enables/disables the tool (`PUT /api/tools`) | Status badge and enabled-count update; on failure a browser alert appears |
| **Tool card** | Available tools grid | **[Modal]** Opens the "Tool Configuration" dialog | Dialog appears |
| **How to create a tool** | Bottom of page | **[Local]** Expands/collapses an instructional list | Section folds/unfolds |

### Register a custom tool form

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Tool ID / Display name / Category / Capability / Provider / Timeout / Description / JSON schema** | Form fields | **[Local]** Capture the tool's metadata | Values update live |
| **Add field** | Metadata section | **[Local]** Adds a blank key/value metadata row | New row appears |
| **Remove** | Metadata row | **[Local]** Deletes that metadata row | Row disappears |
| **Register Tool (submit)** | Form footer | **[API]** Validates, then registers the tool (`POST /api/tools`) | On success: form closes, tool appears in list. On missing ID/name: red *"Provide both an id and a display name."* Shows *"Registering…"* while working. |
| **Reset** | Form footer | **[Local]** Clears all fields back to defaults | Form empties |
| **Cancel** | Form header | **[Local]** Closes the form without registering | Form collapses |

### Tool Configuration dialog

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Tool ID** | Dialog body | **[Local]** Shown but **disabled** | Read-only |
| **Name / Description** | Dialog body | **[Local]** Editable (see note below) | Values update |
| **Enabled checkbox** | Dialog body | **[Local]** Toggles enabled state to be saved | Checkbox toggles |
| **Save** | Dialog footer | **[API]** Saves via `PUT /api/tools` | Dialog closes; card updates. ⚠️ For **built-in** tools, only **Enabled** persists — name/description revert. On failure, a browser alert appears. |
| **Cancel / ✕** | Dialog footer / corner | **[Local]** Closes without saving | Dialog closes |

---

## Workflows page actions

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Refresh from template** | Page header | **[API]** Reloads the currently selected workflow's preview | Diagram/definition reload; shows loading state |
| **Create Workflow** | Page header | **[API]** Saves the current diagram + definition as a workflow (`POST /api/workflows`) | Green *"Workflow "<name>" saved."* on success; red validation on missing id/definition. **Disabled until both a diagram and definition are present.** Shows *"Creating…"* while working. |
| **Refresh (catalog)** | Catalog header | **[API]** Re-fetches the full workflow catalog (`GET /api/workflows`) | Catalog reloads |
| **Category header** | Catalog | **[Local]** Collapses/expands that category group | Templates fold/unfold; chevron rotates |
| **Template card** | Catalog | **[API]** Loads that template's diagram and definition into the visualizer (`GET /api/workflows/{id}/visualize`) | Card highlights; visualizer populates |
| **workflow-id field** | Visualizer header | **[Local]** Sets the ID used for rendering/creating | Value updates |
| **Render** | Visualizer header | **[Local]** Renders the Mermaid diagram text into a visual flow chart (in the browser) | Diagram image appears; red note if source is empty/invalid |
| **Mermaid Diagram box** | Visualizer | **[Local]** Editable diagram source | Editing enables re-render |
| **Definition box** | Visualizer | **[Local]** Editable workflow definition (YAML/C#) | Text updates |

---

## Settings page actions

| Action | Location | Function / Logic | Success / Error states |
| --- | --- | --- | --- |
| **Refresh** (per section) | Each panel header | **[API]** Re-fetches environment summary and executors (`GET /api/settings`, `GET /api/executors`) | Data reloads; shows *"Fetching…"* |
| **Section header** | Each panel | **[Local]** Collapses/expands the panel | Panel folds/unfolds |
| **Mode dropdown** | Tool Executor card | **[Local]** Chooses **Single** or **Parallel** provider mode | Changes how provider checkboxes behave |
| **Provider checkbox** | Tool Executor card | **[Local]** Selects providers. In **Single** mode, a new choice replaces the old; in **Parallel**, multiple can be ticked | Checkboxes update |
| **Save** | Tool Executor card | **[API]** Persists that tool's provider config (`PUT /api/executors`) | Saved silently; on failure a browser alert appears |
| **Agents / Workflows / Tools tile** | Environment panel | **[Local]** Opens a detail list of those items below | Detail drawer opens |
| **✕ (close detail)** | Detail drawer | **[Local]** Closes the detail list | Drawer closes |

---

## Interactive components

### Modals (dialogs)
Used on **Agents** (Create, Configuration) and **Tools** (Configuration). They:
- Open **centered** over a **dimmed, blurred backdrop**.
- Contain form fields plus **Cancel** and a primary action (**Create/Save**).
- Close via the **✕** icon or **Cancel** button.
- **Do not** close on **Escape** or on clicking the backdrop — use the buttons.
- Validate input before saving and show inline red error text on failure.

### Dropdowns (selects)
- **Playground agent selector** — picks the responding agent (resets chat on change).
- **Create/Edit agent Runtime** — lists the runtimes the server supports; currently "Microsoft Agent Framework" (`maf`). Agents saved before the framework migration may still show a legacy "azure" entry, which runs on the same framework runtime.
- **Tool registration** — Category, Capability, Provider selects.
- **Settings executor Mode** — Single/Parallel.
- **Multi-select pickers** — "Pick from enabled tools" and "Pick from available workflows" add items as removable tags.

### Tag inputs
Found in the agent create/edit dialogs for **Tools** and **Workflows**. Type text and press **Enter** or **comma** to commit a tag; click a tag's **×** to remove it. Multiple comma-separated values can be added at once.

### Toggles and checkboxes
- **Theme** and **text-size** toggles in the header (persisted per browser).
- **Enabled** checkboxes on tool cards (save immediately) and in the tool modal (saved on **Save**).
- **Provider** checkboxes on Settings executor cards.

### Collapsibles
- **Workflow categories** (catalog).
- **Settings panels** (Tool Executors, Environment Variables, Environment).
- **"How to create a tool"** (Tools page).
- **Debug panel** log list (Playground).

### Tooltips
- The header **theme** and **text-size** toggles show hover tooltips describing their current state and what a click will do.
- The **Workflows (i)** marker in agent dialogs hints that *"Some workflows may require specific tools to be enabled."*

### Status indicators (not clickable, but important feedback)
- **Connection badge** (debug panel) and **Status** line (composer): disconnected / connecting / connected / reconnecting / error.
- **"streaming…"** and **"generating…"** animated labels during a response.
- **Tool-activity chips** in the transcript: pulsing **…** while a tool runs, green **✓** when it completes (clickable to expand — see the Playground section above).
- **Enabled / Disabled** badges on tool cards.
- **Runtime** badge on agent cards.

For the logic behind when these controls are enabled, disabled, or validated, see [Logic & Rules](logic-rules.md).
