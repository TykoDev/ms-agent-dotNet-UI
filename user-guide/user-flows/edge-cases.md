# Edge Cases & Secondary Features

The [Core Workflows](core-workflows.md) cover the main paths. This page covers the alternative flows, secondary controls, and less-obvious behaviors you will eventually run into.

---

## Managing an in-progress conversation

### Stop a response while it is generating

If an agent is producing a long answer and you want to cut it off:

1. In the Playground, the **Stop** button (amber, square icon, top-right of the chat panel) becomes **active only while a response is streaming**.
2. Click **Stop**. The app asks the backend to cancel the current generation.
3. The log panel records *"Stop requested."* and generation halts. You may see a brief *"Generation stopped."* notice.

When nothing is streaming, the Stop button is greyed out and cannot be clicked.

### Reset the conversation

To start a fresh conversation with the same agent:

1. Click the **Reset** button (circular-arrow icon, top-right of the chat panel).
2. The message history clears, a **new conversation** begins, and the connection re-establishes.
3. The log panel notes *"Conversation reset."*

Reset does **not** delete the agent or any settings — it only clears the current chat thread.

### Switch agents mid-session

Choosing a different agent from the **Agent** dropdown **automatically resets the conversation**. This is intentional: each agent gets a clean thread. If you had an in-progress chat, it is cleared when you switch. The log notes *"Switched agent to <name>."*

---

## Working with the Logs & Telemetry panel

The debug panel beside the chat is a secondary but powerful feature.

- **Collapse/expand:** Click the **chevron** button in the panel header to hide or show the log list while keeping the connection badge visible.
- **Clear logs:** Click **Clear** to empty the list. This only clears the display; it does not affect any conversation.
- **Connection badge:** The colored pill shows the live connection state — **connected** (green), **reconnecting** (yellow), **error** (red), or a neutral grey for disconnected/connecting.
- **Log levels:** Entries are color-coded — **INFO** (green), **DEBUG** (blue), **WARN** (yellow), **ERROR** (red). Some entries expand to show a formatted JSON detail block (e.g., run timing and token counts).
- **History limit:** The panel keeps the most recent entries (older ones drop off automatically), so it never grows without bound.

Use this panel to confirm what the app is doing: when you send a message you will see `agent.run started`, then `agent.run_streaming`, then `agent.run completed` with a duration.

---

## Connection and reconnection behavior

The Playground maintains a persistent real-time connection for streaming.

- On opening the Playground, the app **connects automatically** and joins your conversation channel.
- If the connection drops, it **automatically tries to reconnect**; the badge shows **reconnecting**, then returns to **connected**.
- If it cannot connect at all (e.g., the backend is not running), the badge shows **error** and a red message appears. See [Troubleshooting](../troubleshooting/common-errors.md#the-page-wont-load-or-shows-a-connection-error).
- The **Status** line beneath the message box always shows the current state in words (disconnected, connecting, connected, reconnecting, error).

---

## Editing built-in vs. custom tools

There are two ways a tool can be changed, and they behave differently:

### Quick enable/disable (works for all tools)
The **Enabled** checkbox on a tool card takes effect immediately for any tool, built-in or custom.

### Full edit via the Tool Configuration modal
Clicking a tool card opens a modal where you can edit **Name**, **Description**, and **Enabled**, then click **Save**.

> ⚠️ **Important limitation:** For the **built-in** tools (Bing/Brave search, calculator, knowledge base, run workflow, format web results), only the **Enabled** state is persisted. Editing the **name or description** of a built-in tool may appear to save but **reverts** to the original, because built-in definitions are fixed. Name/description edits are meaningful for **custom** tools you registered. See [Logic & Rules](../ui-ux-reference/logic-rules.md#tools-catalog-vs-execution).

---

## Parallel search across multiple providers

By default a tool like **search** uses a single provider. To combine providers:

1. Go to **Settings → Tool Executors**.
2. On the **search** card, set **Mode** to **Parallel**.
3. Tick **both** `bing` and `brave`.
4. Click **Save**.

Now search queries hit both providers and merge the results. Switch back to **Single** to use just one. (In Single mode, ticking a new provider replaces the previous selection rather than adding to it.)

---

## Exploring the environment summary in depth

The Settings page is more than provider configuration — it is a system inspector.

- **Count tiles are clickable.** In the **Environment** section, click the **Agents**, **Workflows**, or **Tools** tile to open a **detail list** of those items below, with IDs, names, categories, and (for agents) tool/workflow counts.
- **Close the detail** with the **✕** in its header.
- **Environment Variables** section lists configuration keys (Azure AI, Bing, Brave, Knowledge Base). **Secret values are masked** with dots; non-secret values (like endpoints and the "enabled" flag) are shown in full. A missing value shows as **—**.
- Each section (**Tool Executors**, **Environment Variables**, **Environment**) is a **collapsible panel** — click its header to fold it away.
- Every section has a **Refresh** control to re-fetch the latest data from the backend.

---

## Personalizing theme and text size

From the header (visible on every page):

- **Theme:** Click the **moon/sun** icon to switch between **dark** and **light**. The change is instant and remembered by your browser for next time.
- **Text size:** Click the **A / a** icon to switch between **normal** and **small** content density. Also remembered.

These preferences are stored locally in *your* browser, so different browsers or machines can have different settings, and they persist across restarts of the app.

---

## Empty states you may encounter

The app gives helpful messages when there is nothing to show:

| Screen | Empty message | What it means |
| --- | --- | --- |
| Playground (no history) | *"Send a prompt to begin a new conversation…"* | You have not sent anything yet |
| Playground (no agents) | *"No agents are configured yet…"* | No agents exist to chat with — create one |
| Agents | *"No agents have been registered yet…"* | The agent list is empty — use **Create Agent** |
| Tools | *"No tools have been configured yet…"* | The catalog is empty |
| Workflows | *"Add workflow YAML files… or register workflows…"* | No templates found |
| Logs panel | *"Logs will appear here when you interact…"* | No activity logged yet |

These are normal, not errors. They guide you toward the next action.

---

## Refreshing data

Several pages fetch data from the backend once when opened and cache it. If something looks stale (for example, an agent you created in another browser tab is missing), use the **Refresh** button:

- **Agents page** → **Refresh** (top of the Registered Agents section).
- **Tools page** → **Refresh** (top-right).
- **Workflows page** → **Refresh** (in the catalog header) and **Refresh from template** (in the visualizer header).
- **Settings page** → **Refresh** (in each section header).

---

## What happens when the backend restarts

Because the app keeps agents, tools, and workflows **in memory**, restarting the backend **resets everything to the shipped defaults**:

- Custom agents you created are gone; only the sample *Jack Sparrow* returns.
- Custom tools you registered are gone; the six built-ins return.
- Enable/disable overrides revert to their configuration-based defaults.
- Saved provider (executor) choices revert to defaults.

If you need something permanent, it must be added to the backend's seed data or definitions by a developer. See [Logic & Rules → Data persistence](../ui-ux-reference/logic-rules.md#data-persistence).

---

## Keyboard and interaction quirks worth remembering

- **Shift+Enter sends** a chat message; **Enter alone makes a new line**.
- **Enter or comma** commits a **tag** in tools/workflows inputs.
- **Modals do not close** on **Escape** or on clicking the dimmed backdrop — use **✕** or **Cancel**.
- **The help (?) link opens in a new tab** to external GitHub docs, taking you out of the app.
- **Switching agents wipes the current chat** — copy anything you need first.
