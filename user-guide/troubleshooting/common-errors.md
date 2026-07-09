# Common Errors & Troubleshooting

This page lists the messages you may encounter in NetAgentDevUI, explains why each appears, and tells you how to resolve it. Start with the section that matches your situation, or jump to the [full message reference](#full-error-message-reference) at the bottom.

> 🛠️ **A note on who fixes what:** Many issues are resolved inside the web UI (retrying, filling a required field). Others require a developer to change backend configuration — these are marked with the 🛠️ wrench.

---

## First-time expectations (not errors)

Before troubleshooting, know that these are **normal on a fresh install** and not problems:

- **Chat replies with a setup notice instead of an answer.** Expected until Azure AI is connected.
- **Bing/Brave search and Knowledge Base show "Disabled".** Expected until their providers are configured.
- **Only one agent (Jack Sparrow) exists.** That is the shipped sample.

---

## The page won't load, or shows a connection error

**Symptoms:** The browser can't open `http://localhost:5173`, the page is blank, or the debug panel badge is stuck on **error**/**disconnected** and chat never connects.

**Likely causes and fixes:**

1. **The frontend isn't running.** 🛠️ The web UI is served by a dev server on port **5173**. If the address doesn't load at all, the frontend process needs to be started.
2. **The backend isn't running.** 🛠️ The UI loads but can't talk to anything because the backend (port **5158**) is down. Data lists show errors like *"Failed to load agents"* and the chat connection badge shows **error**. Start the backend.
3. **Wrong address or port.** Confirm you are visiting `http://localhost:5173` (the UI), not the backend port.
4. **The backend moved to a different address.** 🛠️ The UI expects the backend at `http://localhost:5158` by default; if it was reconfigured, the UI's `VITE_API_BASE` setting must match.

**How to confirm the backend is reachable:** Open **Settings**. If the **Backend base URL** shows and the counts populate, the backend is up. If every section errors, it is not.

### The embedded UI shows a plain-text 503 page instead of the app

**Symptoms:** When the UI is served by a team's own server (the `NetAgentDevUI` package) — e.g. at `/dev-ui` — the page shows a "Service Unavailable" text message with setup guidance instead of the application.

- **Why:** The web UI files were not embedded into the server when it was built (the `frontend/dist` bundle was missing at build time). The chat API itself still works — only the visual UI is missing.
- **Fix:** 🛠️ A developer builds the frontend (`pnpm -C frontend install && pnpm -C frontend build`) and then rebuilds the server/package. The 503 page itself explains this.

### The sidebar is missing sections I expected

**Symptoms:** The sidebar shows fewer icons than this guide describes — e.g. only Playground and Agents; no Tools, Workflows, or Settings. The Agents page may also say **read-only** and have no Create button.

- **Why:** This is **capability discovery, not a bug**. At startup the app asks the server which features it supports and hides the rest. Minimal hosts (the UI embedded in a team's own server) support only chat and a read-only agent list.
- **Fix:** None needed. To get the full feature set, run the standalone dev app instead. See [Navigation → Visibility logic](../getting-started/03-navigation.md#visibility-logic).

### The UI loads but calls the wrong server address

**Symptoms:** The page renders but every data load fails, and the browser console shows requests going to an unexpected address (or cross-origin errors).

- **Why:** The frontend's `VITE_API_BASE` build setting doesn't match how the app is being served. It must be **set** (e.g. `http://localhost:5158`) for the standalone dev setup, but **unset** when the UI is embedded in a server via the NuGet package — embedded mode uses same-origin URLs automatically.
- **Fix:** 🛠️ For standalone use, set `VITE_API_BASE` in `frontend/.env.development` to the backend's address. For embedded use, remove/unset it and rebuild the frontend, then rebuild the host.

---

## Chat problems

### "Azure AI is not configured…"
> *"Azure AI is not configured. Set AzureAI:Enabled=true and provide Endpoint, ApiKey, and Model … to enable chat."*

- **Why:** No AI endpoint is connected, so the app returns setup guidance instead of a real answer. This is the expected out-of-the-box state.
- **Fix:** 🛠️ A developer enables Azure AI on the backend (endpoint, model, key) and restarts it. Verify on **Settings → Environment → Azure AI Enabled = Yes**. Full steps in [Account Setup](../getting-started/02-account-setup.md#enabling-live-ai-chat).

### "Agent '<id>' is not registered."
- **Why:** The chat tried to use an agent that no longer exists — commonly because the **backend restarted** (wiping in-memory agents) while your browser still referenced the old one, or the agent was created in a different session.
- **Fix:** Click **Refresh** on the Agents page, or reselect an agent from the Playground dropdown. If it's gone, recreate it. See [What happens when the backend restarts](../user-flows/edge-cases.md#what-happens-when-the-backend-restarts).

### "Agent runtime failed: …"
- **Why:** The agent runtime (Microsoft Agent Framework) hit an error while generating — e.g., an invalid API key, a wrong endpoint or model/deployment name, quota/rate limits, or a network problem. The message often includes a status and code from the AI service.
- **Fix:** 🛠️ Check the Azure AI configuration values on **Settings → Environment Variables** (endpoint, model, key present and correct). A `401`/`403` suggests a bad key; a `404` suggests a wrong model/deployment or endpoint; a `429` suggests rate limiting.

### "The agent runtime encountered an error. Check logs for details."
- **Why:** Something failed inside the agent runtime that wasn't surfaced as a specific error.
- **Fix:** 🛠️ Check the backend logs. Also review the **Logs & Telemetry** panel for the failing run's detail.

### A tool chip's result shows "Tool '<id>' failed: …"
- **Why:** The agent called one of its tools and the tool's execution failed (missing provider key, network problem, bad arguments). The failure is returned to the agent, which usually explains it in its reply; expand the tool chip to see the raw error.
- **Fix:** Check the tool's configuration (e.g., search/knowledge-base keys — see [A tool is stuck on "Disabled"](#a-tool-is-stuck-on-disabled)) and retry. Persistent failures: 🛠️ check backend logs.

### An agent's tool never seems to be used
- **Why:** Tools that are **disabled**, or catalog-only custom tools with no executor wired up in the backend, are silently not offered to the model — the agent simply answers without them.
- **Fix:** Enable the tool on the **Tools** page, or 🛠️ have a developer implement the tool's executor. See [Tools: catalog vs. execution](../ui-ux-reference/logic-rules.md#tools-catalog-vs-execution).

### "Streaming cancelled." / "Generation stopped." / "Background stream failed."
- **Why:** *Streaming cancelled* / *Generation stopped* appear when you (or a new message) stopped an in-progress response — usually intentional. *Background stream failed* means the response task errored out.
- **Fix:** None needed if you pressed **Stop** or sent a new message. If it happened on its own, retry; if it persists, 🛠️ check backend logs.

### The Send button is greyed out and won't click
- **Why:** Sending is blocked by design when any of these is true: the message box is empty, no agent is selected, no agents exist, the app is still connecting, or a response is already streaming.
- **Fix:** Type a message, select an agent, wait for **connected** status, or let the current response finish (or press **Stop**). Remember: **Shift+Enter sends**, plain **Enter** makes a new line. See [Logic & Rules](../ui-ux-reference/logic-rules.md#chat-input-and-sending).

### My conversation disappeared
- **Why:** Switching agents, pressing **Reset**, or reloading the page **clears the chat**. Chat history is not saved.
- **Fix:** This is expected. Copy anything important before switching agents or resetting.

---

## Agent problems

### "Agent id and name are required."
- **Why:** You tried to create an agent without filling in both the **Agent ID** and **Display Name**.
- **Fix:** Fill in both fields, then submit.

### "Failed to create agent" / "Failed to update agent"
- **Why:** The backend couldn't be reached or rejected the request.
- **Fix:** Check the backend is running (see [connection section](#the-page-wont-load-or-shows-a-connection-error)), then try again.

### My agent's tools didn't all save
- **Why:** When saving an agent, **only currently-enabled tools are kept**; disabled or unknown tool tags are silently dropped.
- **Fix:** Enable the tool on the **Tools** page first, then add it to the agent. See [Tool availability logic](../ui-ux-reference/logic-rules.md#tool-availability-logic).

### The agent I created is gone after a restart
- **Why:** Agents live in memory; restarting the backend resets to the shipped sample. Not a bug.
- **Fix:** Recreate it, or 🛠️ have a developer add it to the backend's seed data.

---

## Tool problems

### "Provide both an id and a display name."
- **Why:** You tried to register a tool without a **Tool ID** and **Display name**.
- **Fix:** Provide both, then submit.

### "Unable to load tools" (with a Try again button)
- **Why:** The tool catalog couldn't be fetched from the backend.
- **Fix:** Click **Try again**. If it keeps failing, confirm the backend is running.

### A browser alert: "Failed to update tool" / "Failed to save tool"
- **Why:** Toggling or saving a tool couldn't reach the backend or was rejected.
- **Fix:** Dismiss the alert, confirm the backend is up, and retry.

### I renamed a built-in tool but it reverted
- **Why:** For the six built-in tools, only the **Enabled** state is saved — name and description are fixed.
- **Fix:** This is expected. Name/description edits only stick for **custom** tools you registered. See [Editing built-in vs custom tools](../user-flows/edge-cases.md#editing-built-in-vs-custom-tools).

### A tool is stuck on "Disabled"
- **Why:** Tools needing external services (Bing, Brave, Knowledge Base) are auto-disabled until their configuration is present.
- **Fix:** 🛠️ Configure the provider's endpoint and key, or simply tick the **Enabled** checkbox to override (note it won't return real data without configuration).

---

## Workflow problems

### "Provide a workflow id before creating." / "Provide a workflow definition before creating."
- **Why:** You clicked **Create Workflow** without an ID and/or a definition.
- **Fix:** Enter a workflow ID and make sure the **Definition** box has content. The **Create Workflow** button is also disabled until both a diagram and definition exist.

### "Provide Mermaid DSL to render the workflow diagram."
- **Why:** You clicked **Render** with an empty diagram box.
- **Fix:** Paste or type Mermaid diagram source into the **Mermaid Diagram** box, then click **Render**.

### The diagram won't render / shows a red error
- **Why:** The Mermaid source is empty or uses syntax the in-browser renderer doesn't understand.
- **Fix:** Start from a shipped template's diagram (select a template to load valid source), then edit incrementally.

### "Workflow '<id>' not found."
- **Why:** The requested workflow doesn't exist in the catalog (wrong ID, or created in a different session that has since reset).
- **Fix:** Select the workflow from the catalog list instead of typing an ID, or **Refresh** the catalog.

### "Failed to load workflows" / "Failed to create workflow"
- **Why:** The backend couldn't be reached or rejected the request.
- **Fix:** Confirm the backend is running and retry.

---

## Settings problems

### "No executor configurations available."
- **Why:** The backend returned no configurable tools.
- **Fix:** Click **Refresh**. If still empty, 🛠️ confirm the backend's tool executors are registered.

### A browser alert: "Failed to save executor"
- **Why:** Saving a provider choice couldn't reach the backend.
- **Fix:** Confirm the backend is up and click **Save** again.

### Environment values show "—" or dots
- **Why:** **—** means a value isn't set; **dots** mean a secret value is masked for safety. Neither is an error.
- **Fix:** 🛠️ To set a missing value, a developer adds it via configuration/environment variables. Masking is intentional and cannot (and should not) be revealed in the UI.

---

## General "Failed to load…" messages

Messages like *"Failed to load agents/tools/workflows/environment summary/executors"* almost always mean **the frontend couldn't reach the backend**.

**Checklist:**
1. Is the backend running on port **5158**? 🛠️
2. Does **Settings** show the Backend base URL and populate counts?
3. Try the page's **Refresh** / **Try again** button.
4. Reload the browser tab.
5. 🛠️ If it persists, check the backend console for errors and confirm the UI's API address matches the backend.

---

## Full error message reference

| Message | Where it appears | Category | Quick resolution |
| --- | --- | --- | --- |
| *Azure AI is not configured…* | Chat (red) | Config | 🛠️ Enable Azure AI on the backend |
| *Agent '<id>' is not registered.* | Chat (red) | State | Refresh/reselect agent; recreate if gone |
| *Agent runtime failed: …* | Chat (red) | Config/Service | 🛠️ Verify endpoint/model/key; check backend logs |
| *The agent runtime encountered an error…* | Chat (red) | Service | 🛠️ Check backend logs |
| *Tool '<id>' failed: …* | Tool chip result (expanded) | Tools | Check tool config/keys; 🛠️ check logs |
| *Streaming cancelled. / Generation stopped.* | Chat (red) | Normal | Usually intentional; retry |
| *Background stream failed.* | Chat (red) | Service | Retry; 🛠️ check logs |
| *ConversationId is required / UserMessage is required* | Chat (API) | Validation | Ensure a message is sent with an active conversation |
| *Agent id and name are required.* | Agent create | Validation | Fill ID and Name |
| *Provide both an id and a display name.* | Tool register | Validation | Fill ID and name |
| *Provide a workflow id before creating.* | Workflow create | Validation | Enter a workflow ID |
| *Provide a workflow definition before creating.* | Workflow create | Validation | Add a definition |
| *Provide Mermaid DSL to render…* | Workflow render | Validation | Add diagram source |
| *Workflow '<id>' not found.* | Workflow preview | State | Select from catalog / refresh |
| *Tool id is required. / Tool <id> not found.* | Tool update (API) | Validation | Ensure a valid tool ID |
| *Tool is required.* | Executor save (API) | Validation | Retry save |
| *Unable to load tools* | Tools page | Connection | Try again / check backend |
| *No executor configurations available.* | Settings | State | Refresh / 🛠️ check backend |
| *Failed to load agents/tools/workflows/…* | Various | Connection | Confirm backend, refresh, reload |
| *Failed to create/update/save …* | Various (alerts) | Connection | Confirm backend, retry |
| *No agents are configured yet…* | Playground | Empty state | Create an agent |

---

## Frequently asked questions

**Q: I set up Azure AI but chat still shows the setup message. Why?**
A: 🛠️ The backend likely needs a restart after the configuration change, and all three of Enabled/Endpoint/Model plus the API key must be present. Verify on **Settings → Environment**.

**Q: Everything I created disappeared. Did I do something wrong?**
A: No. The app stores agents, tools, workflows, and toggles **in memory**; a backend restart resets them to defaults. Only your theme/text-size preferences are saved (in your browser).

**Q: Why can't I press Enter to send a chat message?**
A: By design — **Enter** adds a new line and **Shift+Enter** sends, so you can write multi-line prompts.

**Q: Why does clicking outside a dialog not close it?**
A: The create/edit dialogs only close via their **✕** or **Cancel** buttons — not by clicking the backdrop or pressing Escape.

**Q: Is my data secure?**
A: The app has **no authentication** and is meant for `localhost` only. Don't expose it on a network. Secrets are entered via backend configuration and shown masked in the UI. See [Account Setup → Security](../getting-started/02-account-setup.md#security-implication-read-this).

---

Still stuck? Cross-reference the [Logic & Rules](../ui-ux-reference/logic-rules.md) page to confirm expected behavior, and check the **Logs & Telemetry** panel in the Playground for detailed, timestamped clues about what the app attempted.
