# Logic & Rules

This page explains the behind-the-scenes rules that govern the interface from a user's point of view: what makes a button clickable, how forms are validated, what is (and isn't) saved, and how the app decides what to show. Understanding these removes most surprises.

---

## Permissions and access

There is **one implicit role** — the local user — with **full access to everything**. There are no admin-only screens, no read-only modes, and no per-feature permissions. See [Account Setup](../getting-started/02-account-setup.md#user-roles).

The only thing resembling a "gate" is **configuration**: certain features are *present* but only *function* once the backend is configured:

| Feature | Always visible? | Fully functional when… |
| --- | --- | --- |
| Creating agents/tools/workflows | Yes | Always |
| Chatting (real AI answers) | Yes | Azure AI is configured |
| Bing / Brave web search tools | Yes | The provider's endpoint + key are configured |
| Knowledge Base Lookup tool | Yes | Azure AI Search endpoint, key, and index are configured |

---

## Enabled / disabled button logic

Buttons and controls turn on and off based on the current state. The important rules:

### Chat input and sending
The **Send** button is enabled **only when all** of the following are true:
- The message box contains **non-whitespace text**.
- The app is **not currently connecting**.
- A response is **not already streaming**.
- **At least one agent exists** and **an agent is selected**.

Key detail: **Shift+Enter sends** the message; **Enter alone inserts a new line**. This is deliberate so you can compose multi-line prompts.

### Stop button
Enabled **only while a response is actively streaming**. Otherwise greyed out.

### Reset button and agent selector
Disabled when **no agents exist** (nothing to reset or select).

### Create Workflow button
Disabled until **both** a diagram **and** a definition are present in the visualizer. This prevents saving an empty workflow.

### Submit buttons during requests
Create/Save/Register buttons **disable themselves while a request is in flight** and show progress text (*"Creating…", "Saving…", "Registering…", "Creating…"*), preventing duplicate submissions.

### Refresh buttons
Disabled while a load is already in progress.

---

## Form validation rules

### Create Agent
| Rule | Behavior |
| --- | --- |
| **Agent ID required** | Empty ID blocks submit → *"Agent id and name are required."* |
| **Display Name required** | Empty name blocks submit → same message |
| **Tools filtered** | Only tools that are **currently enabled** are saved; disabled/unknown tool tags are dropped |
| **Temperature range** | The create slider ranges **0–1**. The backend accepts **0–2**; any value outside 0–2 falls back to a default of **0.3** |
| **ID convention** | Guidance: *"Unique, lowercase, underscore allowed."* (Not strictly enforced, but recommended) |
| **Trimming** | Leading/trailing spaces are trimmed from ID, name, description, and instructions |

The Agent **ID is used as the unique key** — creating an agent whose ID matches an existing one **overwrites** that agent (an "upsert").

### Edit Agent
- The **ID field is locked** (read-only); you cannot rename an agent's identity.
- Temperature here is entered as a **number (0–2)**.
- Same tool-filtering and trimming rules as create.

### Register Tool
| Rule | Behavior |
| --- | --- |
| **Tool ID required** | Empty ID blocks submit → *"Provide both an id and a display name."* |
| **Display name required** | Empty name blocks submit → same message |
| **Metadata** | Only key/value rows where **both** fields are filled are kept |
| **Uniqueness** | A tool ID matching an existing one **replaces** that entry |

### Create Workflow
| Rule | Behavior |
| --- | --- |
| **Workflow ID required** | Empty → *"Provide a workflow id before creating."* |
| **Definition required** | Empty → *"Provide a workflow definition before creating."* |
| **Diagram + definition** | The button itself stays disabled until both exist |

### Tool Executor (Settings)
- A tool identifier is required to save (handled implicitly per card).
- **Single mode:** selecting a provider **replaces** the current selection.
- **Parallel mode:** multiple providers can be selected and are queried together.

---

## Tool availability logic

When the Tools page loads, each tool's **Enabled/Disabled** status is decided like this:

1. **Base availability from configuration.** Tools that need external services are considered available only when their configuration is present:
   - **Bing search** → needs a Bing endpoint **and** key.
   - **Brave search** → needs a Brave endpoint **and** key.
   - **Knowledge base** → needs an Azure AI Search endpoint, key, **and** index.
   - All other tools (calculator, run workflow, format web results, custom tools) → available by default.
2. **User override wins.** If you tick or untick a tool's **Enabled** checkbox, your choice overrides the configuration-based default (for as long as the backend keeps running).

So a search tool may show **Disabled** on a fresh, unconfigured install — that reflects missing configuration, not a bug.

---

## Tools: catalog vs. execution

There is an important distinction between a tool **existing in the catalog** and a tool **actually running**:

- **The catalog** is the list you see on the Tools page. Registering a tool adds an entry so agents can *reference* it and so it appears in the agent editor's tool picker.
- **Execution** is what happens when an agent actually calls a tool during a chat. Only tools with a wired-up executor in the backend (search, knowledge base, run workflow, format results) actually *do* something. A brand-new custom tool is catalogued but will not perform real work until a developer implements its executor.

**Editing built-in tools:** For the six built-in tools, only the **Enabled** flag is persisted. Editing a built-in's **name or description** in the modal may appear to save but **reverts**, because built-in definitions are fixed. Name/description editing is meaningful for **custom** tools you registered.

---

## How chat works (the logic you see as a user)

When you send a message, this sequence occurs:

1. **Validation** — your message must be non-empty and an agent must be selected.
2. **Your message posts** to the backend for the selected agent, tagged with a conversation ID.
3. **The backend streams back updates** over a live connection, in phases:
   - **started** → an empty agent bubble appears and *"streaming…"* shows.
   - **text** → chunks of text append to the agent bubble as they arrive.
   - **toolCall / toolResult** → a **tool-activity chip** appears in the transcript (pulsing while the tool runs, ✓ when done); the text that follows renders below the chip.
   - **completed** → streaming ends; the run's duration is logged.
   - **error** → a red message appears and streaming stops.
4. **Tools mid-conversation** — if an agent decides to use a tool, the call shows as a collapsible chip (click to inspect its arguments and result as JSON), and the agent then continues its answer using that result. (This requires a configured AI runtime.)

**When Azure AI is not configured**, step 3 immediately returns an **error** phase carrying the setup-guidance message instead of a real answer. This is the expected out-of-the-box behavior.

---

## Conversation and connection rules

- **One conversation at a time** per Playground session, identified by a conversation ID.
- **Switching agents starts a new conversation** and clears the current messages.
- **Reset** creates a new conversation ID and clears messages.
- The live connection **auto-reconnects** if dropped, rejoining your conversation channel automatically.
- Sending a **new message cancels any prior in-flight generation** for that same conversation before starting the new one.

---

## Data persistence

Understanding what survives and what doesn't:

| Data | Where it lives | Survives backend restart? |
| --- | --- | --- |
| Agents you create/edit | Backend memory | ❌ No — resets to the sample *Jack Sparrow* |
| Tools you register | Backend memory | ❌ No — resets to the six built-ins |
| Tool enable/disable overrides | Backend memory | ❌ No — reverts to config-based defaults |
| Provider (executor) choices | Backend memory | ❌ No — reverts to defaults |
| Workflow templates | Backend files + memory | Shipped templates persist; ones you create in-session are in memory |
| **Theme & text-size preferences** | **Your browser** | ✅ **Yes** — stored locally per browser |
| Chat history | Browser session only | ❌ No — cleared on reset, agent switch, or reload |

**Takeaway:** The app is a **volatile playground**, not a system of record. Treat everything you create as temporary unless a developer adds it to the backend's seed data or definition files. Only your **display preferences** are truly saved (in your browser).

---

## What ships by default (seed data)

On a fresh backend start, the system is pre-populated:

- **1 agent** — *Jack Sparrow* (`pirate`): a pirate persona with the `search-brave` and `run_workflow` tools and the `workflow_deepresearch` workflow attached, temperature 1.0.
- **6 built-in tools** — `search-bing`, `search-brave`, `calculator`, `knowledge-base`, `run_workflow`, `format_web_results` (plus sample function entries).
- **8 workflow templates** — Agents Quickstart, Checkpoint Resumer, Concurrent Fan-out, Math Chat Tutor, Marketing Copy Flow, Human In The Loop Escalation, Deep Research Orchestrator, and Advanced Web Results (a mix of YAML and C#).

---

## State-dependent messages (what the UI tells you and why)

| You see… | Because… |
| --- | --- |
| *"No agents are configured yet…"* | The agent registry returned an empty list |
| *"Azure AI is not configured…"* | Chat was attempted but no AI endpoint is connected |
| A tool marked **Disabled** on load | Its required configuration is missing (or you disabled it) |
| **Create Workflow** greyed out | The diagram and/or definition box is empty |
| **Send** greyed out | No text, no agent, still connecting, or already streaming |
| **Stop** greyed out | Nothing is currently streaming |
| A masked value (dots) in Settings | That configuration value is a secret and is hidden for safety |
| **—** in an environment variable | That value is not set |

For the actual error text and remedies, continue to [Troubleshooting → Common Errors](../troubleshooting/common-errors.md).
