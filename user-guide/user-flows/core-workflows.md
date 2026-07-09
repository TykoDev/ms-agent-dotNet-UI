# Core User Workflows

Step-by-step instructions for the most important things you can do in NetAgentDevUI. Each workflow tells you **where to go**, **what to click or type**, **what the system does**, and **what you should see** when it works.

> **Before you start:** All of these work immediately, with one exception — **Workflow 1 (chatting)** only returns real AI answers once Azure AI is connected (see [Account Setup](../getting-started/02-account-setup.md#enabling-live-ai-chat)). Until then, chatting still *works* but returns a setup-guidance notice.
>
> These workflows assume the **full standalone dev app**. On minimal hosts (the UI embedded in a team's own server), agent editing is hidden and the Tools/Workflows/Settings sections may not appear — see [Navigation → Visibility logic](../getting-started/03-navigation.md#visibility-logic).

---

## Workflow 1: Chat with an agent

The Playground is the heart of the app. This is how you have a live, streaming conversation.

**Step 1 — Go to the Playground.**
Click the **play-circle** icon in the sidebar (or the logo). This is also the screen you land on when the app opens.

**Step 2 — Pick an agent.**
In the top-right of the chat panel, use the **Agent** dropdown to choose who you are talking to. On a fresh install, *Jack Sparrow* is already selected. The dropdown lists every registered agent by name.

**Step 3 — Type your message.**
Click into the large text box at the bottom (placeholder: *"Ask the agent something… (Shift+Enter to send)"*) and type your prompt.

> ⌨️ **Key behavior:** Press **Shift+Enter to send**. Pressing **Enter alone adds a new line** — it does *not* send. You can also click the blue **Send** button.

**Step 4 — Send and watch the response stream.**
When you send:
- The system verifies your message is not empty and that a connected agent is selected.
- Your message appears immediately as a **blue bubble on the right**.
- The app opens (or reuses) a real-time connection to the backend and asks the selected agent to respond.
- The agent's reply appears as a **grey bubble on the left**, filling in **word by word** as it is generated. A pulsing *"streaming…"* label shows while it is still being written.
- If the agent uses one of its tools (say, web search), a **tool-activity chip** appears in the transcript — a small pill reading `tool: <name>` with a pulsing "…" while it runs and a green ✓ when it finishes. **Click the chip** to expand the call's arguments and result (as JSON); click again to collapse. The reply then continues below the chip.
- The status line reads **"generating…"** during this time.

**Step 5 — Read the result.**
When the agent finishes, the *"streaming…"* indicator disappears and the message is complete. The **Logs & Telemetry** panel (right side) records the run, including how long it took.

**What success looks like:** A complete grey reply bubble, the status line back to **"connected,"** and an `agent.run completed` entry in the log panel.

**If you instead see a red notice** saying *"Azure AI is not configured…"*, chat is working but no AI endpoint is connected yet. That is expected on a fresh install — see [Account Setup](../getting-started/02-account-setup.md#enabling-live-ai-chat).

---

## Workflow 2: Create a new agent

Design your own agent with a custom personality and skills.

**Step 1 — Go to Agents.**
Click the **people** icon in the sidebar.

**Step 2 — Open the create form.**
Click the **Create Agent** button (top-right). A dialog titled **"Create Agent"** opens over the page.

**Step 3 — Fill in the details.**

| Field | Required? | What to enter |
| --- | --- | --- |
| **Agent ID** | ✅ Yes | A unique identifier. Use lowercase with underscores, e.g. `pirate_captain_007`. |
| **Display Name** | ✅ Yes | The friendly name shown in menus, e.g. `Captain Redbeard`. |
| **Runtime** | — | Where the agent runs. Defaults to **Microsoft Agent Framework** (`maf`), the runtime the server supports. |
| **Temperature** | — | A slider from **0.0** (focused, predictable) to **1.0** (creative, varied). The current value is shown beside the slider. |
| **System Instructions** | — | Free text describing the agent's persona and rules, e.g. *"You are a helpful pirate who loves treasure."* |
| **Tools** | — | Skills the agent may use. Type a tool ID and press **Enter** or **comma** to add it as a tag, or pick from the **"Pick from enabled tools"** dropdown. |
| **Workflows** | — | Multi-step recipes to associate. Added the same way as tools, via tag input or the **"Pick from available workflows"** dropdown. |

**Step 4 — Submit.**
Click **Create Agent** at the bottom of the dialog.
- The system checks that **ID and Name are filled in**. If either is missing, it shows *"Agent id and name are required."* and does not submit.
- Only tools that are currently **enabled** are kept when saving; unknown or disabled tool tags are dropped.
- On success, the dialog closes, and the new agent appears as a card in **Registered Agents**. It is also immediately available in the Playground's agent dropdown.

**What success looks like:** The dialog closes and a new card with your agent's name, ID, and runtime badge appears in the grid.

> 💡 The button reads **"Creating…"** while the request is in flight. If nothing happens, check for a red validation message inside the dialog.

---

## Workflow 3: View and edit an existing agent

**Step 1 — Go to Agents** and find the agent's card under **Registered Agents**.

**Step 2 — Open it.**
Click anywhere on the agent **card**. The **"Agent Configuration"** dialog opens, pre-filled with the agent's current settings.

**Step 3 — Change what you need.**
You can edit the **Display Name, Runtime, Temperature** (0–2 here), **Description, System Instructions, Tools,** and **Workflows**. The **Agent ID is locked** and cannot be changed. Tools and workflows use the same tag-and-picker controls as the create form.

**Step 4 — Save.**
Click **Save** (it shows **"Saving…"** while working). The dialog closes and the card updates with your changes. The Playground picks up the changes too.

**To discard changes:** click **Cancel** or the **✕** in the corner — nothing is saved.

---

## Workflow 4: Register a custom tool

Add a new capability to the tool catalog so agents can reference it.

**Step 1 — Go to Tools.**
Click the **wrench** icon in the sidebar.

**Step 2 — Open the registration form.**
Click **Register Tool** (top-right). An inline **"Register a custom tool"** form appears at the top of the page.

**Step 3 — Fill in the fields.**

| Field | Required? | Notes |
| --- | --- | --- |
| **Tool ID** | ✅ Yes | Unique identifier, e.g. `web-search`. |
| **Display name** | ✅ Yes | Human-friendly name, e.g. `Web Search`. |
| **Category** | — | Currently only **Tool**. |
| **Capability** | — | Choose the kind: Function calling, Search & retrieval, Code interpreter, Web grounding, Remote MCP server, OpenAPI action group, or Custom. |
| **Provider** | — | Generic, Azure AI Foundry, OpenAI, Anthropic, Amazon Bedrock, or Google. |
| **Timeout (ms)** | — | Optional numeric timeout. |
| **Description** | — | What the tool does. |
| **JSON schema / configuration** | — | Optional parameters schema or provider settings, stored as metadata. |
| **Metadata** | — | Add any number of custom **key/value** pairs with **Add field**; remove with **Remove**. |

**Step 4 — Register.**
Click **Register Tool** at the bottom of the form.
- The system checks that **ID and name are provided**; otherwise it shows *"Provide both an id and a display name."*
- On success, the form closes and the new tool appears in the **Available tools** list.

**Step 5 — Use it.**
Assign the tool to an agent from the [Agents page](#workflow-2-create-a-new-agent), then test it in the [Playground](#workflow-1-chat-with-an-agent).

> ⚠️ **Note on functionality:** Registering a tool adds it to the catalog so agents can *reference* it. For a tool to actually *do* something at runtime, a developer must wire up its executor in the backend. See [Logic & Rules](../ui-ux-reference/logic-rules.md#tools-catalog-vs-execution).

---

## Workflow 5: Enable or disable a tool

Control which capabilities are available to agents.

**Step 1 — Go to Tools.**

**Step 2 — Find the tool** in the **Available tools** grid. Each card shows an **Enabled** / **Disabled** status badge.

**Step 3 — Toggle it.**
Use the **Enabled** checkbox in the bottom-right of the tool card. Checking or unchecking it saves immediately (there is no separate save button for this action).

**What success looks like:** The status badge flips between **Enabled** (green) and **Disabled** (grey), and the "enabled" count near the top of the list updates.

> Some tools (Bing/Brave search, knowledge base) start **Disabled** because they need backend configuration. You can still toggle them, but they only return real results once configured. See [Account Setup](../getting-started/02-account-setup.md#optional-enabling-search-and-knowledge-base-tools).

---

## Workflow 6: Explore and visualize a workflow

Understand a multi-step agent recipe and see its flow diagram.

**Step 1 — Go to Workflows.**
Click the **branch** icon in the sidebar.

**Step 2 — Browse the catalog.**
On the left, the **Workflow Catalog** groups templates by category (e.g., `dotnet/Agents`, `yaml/Marketing`, `research`). Click a category header to **collapse or expand** it.

**Step 3 — Select a template.**
Click any template card (e.g., *Deep Research Orchestrator*). The right side loads its details:
- A **Mermaid Diagram** box containing the diagram source, which is **rendered into a visual flow chart** right below it.
- A **Definition** box showing the underlying recipe in **YAML** or **C#** (the label tells you which).
- Tags, category, and the source file path.

**Step 4 — Adjust and re-render (optional).**
You can edit the **Mermaid Diagram** text and click **Render** to preview your changes as an updated diagram. This does not save anything — it is a live preview.

**What success looks like:** A rendered flow-chart diagram appears, and the definition text is populated.

---

## Workflow 7: Create (save) a new workflow

**Step 1 — Go to Workflows** and start from an existing template, or type a fresh **workflow-id** into the ID box in the visualizer header.

**Step 2 — Provide the content.**
Make sure both boxes are filled:
- **Mermaid Diagram** — the diagram source.
- **Definition** — the workflow recipe (YAML or C#).

The **Create Workflow** button stays **disabled until both a diagram and a definition are present.**

**Step 3 — Create.**
Click **Create Workflow** (top-right; it reads **"Creating…"** while working).
- If the ID is empty you'll see *"Provide a workflow id before creating."*
- If the definition is empty you'll see *"Provide a workflow definition before creating."*
- On success you'll see a green confirmation: **"Workflow "<name>" saved."** and it is added to the catalog.

---

## Workflow 8: Choose which provider powers a tool

Decide, for example, whether web search uses **Bing**, **Brave**, or both.

**Step 1 — Go to Settings.**
Click the **gear** icon in the sidebar.

**Step 2 — Open Tool Executors.**
The **Tool Executors** section is at the top and open by default. Each configurable tool (e.g., **search**, **knowledge-base**) has its own card.

**Step 3 — Pick a mode.**
Use the **Mode** dropdown on the tool card:
- **Single** — use exactly one provider. Selecting a provider replaces the previous choice.
- **Parallel** — query **multiple** providers at once and merge results. You can tick several provider checkboxes.

**Step 4 — Select providers.**
Tick the **provider** checkboxes you want (e.g., **bing**, **brave** for search; **azure-search** for knowledge base).

**Step 5 — Save.**
Click **Save** on that tool's card. The choice is stored on the backend. (There is no page-wide save; each tool card saves independently.)

**What success looks like:** The Save completes without an error alert. Your provider choice now governs how that tool runs.

---

## Data entry & forms — quick reference

| Form | Required fields | Key validation |
| --- | --- | --- |
| **Chat message** (Playground) | Message text | Cannot be empty/whitespace; an agent must be selected and connected |
| **Create Agent** | Agent ID, Display Name | *"Agent id and name are required."* Only enabled tools are kept |
| **Edit Agent** | (ID locked) | Same tag/picker rules; temperature 0–2 |
| **Register Tool** | Tool ID, Display name | *"Provide both an id and a display name."* |
| **Create Workflow** | Workflow ID, Definition (+Diagram) | Button disabled until diagram & definition exist; ID and definition validated on click |
| **Tool Executor** | Tool (implicit) | Save per-card; mode Single vs Parallel changes provider selection |

**Input formatting tips:**
- **Agent IDs and Tool IDs:** keep them unique; lowercase with underscores or hyphens is the convention.
- **Tag inputs (tools/workflows):** press **Enter** or **comma** to commit a tag; click the **×** on a tag to remove it. You can also comma-separate several at once.
- **Temperature:** 0 = deterministic/focused, higher = more creative. The create slider goes 0–1; the edit dialog accepts up to 2.

For the exhaustive button-by-button catalog, see [Actions & Buttons](../ui-ux-reference/actions-buttons.md). For less-common paths, see [Edge Cases](edge-cases.md).
