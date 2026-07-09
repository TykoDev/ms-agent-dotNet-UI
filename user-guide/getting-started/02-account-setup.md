# Account Setup & Access

This page explains how to open the application, what to expect around logging in and user roles, and the one optional setup step that unlocks real AI answers.

## There is no login screen

NetAgentDevUI is a **local development tool**. It has **no sign-up, no login, no password, and no user accounts**. When the app is running, you simply open its address in a web browser and you are in — with full access to every feature.

- **App address (web UI):** `http://localhost:5173`
- **Backend address (API):** `http://localhost:5158`

> **Why no login?** The app is meant to run only on your own machine (`localhost`) for development and experimentation. Because it assumes a single trusted user on a private machine, it deliberately skips authentication to stay simple and zero-configuration.

### Security implication (read this)

Because there is no authentication:

- **Anyone who can reach the address has complete control** — they can create, edit, enable, disable, and delete-by-restart any agent, tool, or workflow, and can chat using your configured AI endpoint.
- **Do not expose the app to the internet or a shared network.** Keep it on `localhost`. If you must share it, put it behind your own protected gateway.
- Configuration secrets (like AI keys) are entered through files/environment variables, never typed into the web UI, and are shown **masked** on the Settings page.

## User roles

There is a **single, implicit role: the local user.** Every visitor sees the same five screens and can perform every action. There are **no admin-only areas, no read-only accounts, and no permission tiers** in the interface.

| Capability | Who can do it |
| --- | --- |
| Chat with agents | Anyone with the app open |
| Create / edit agents | Anyone with the app open |
| Register / enable / disable tools | Anyone with the app open |
| Create / visualize workflows | Anyone with the app open |
| View environment & choose providers | Anyone with the app open |

The only real "gate" in the app is **configuration**, not permissions: certain tools and live chat only *function* once the backend is configured with the right endpoints and keys (see below). The buttons are always visible; they just return guidance until configured.

## Opening the app for the first time

1. Make sure the application is running. This usually means a developer has started two processes: the **backend** (the API + real-time chat server) and the **frontend** (the web UI). 🛠️ If nothing loads, see [Troubleshooting](../troubleshooting/common-errors.md#the-page-wont-load-or-shows-a-connection-error).
2. Open a modern web browser (Chrome, Edge, Firefox).
3. Go to **`http://localhost:5173`**.
4. You should land on the **Playground** screen with the *Jack Sparrow* sample agent already selected.

You are now fully "logged in." Nothing else is required to explore.

## Enabling live AI chat

Out of the box, the app is fully interactive **except** that chatting returns a **setup-guidance message** instead of a real AI answer. This is expected. To get genuine streaming AI responses, the backend must be connected to an **Azure AI** endpoint. This is a **one-time, developer-level step**, done outside the web UI.

> 🛠️ **This step requires editing a configuration file or setting environment variables on the machine running the backend. It is not done through the web interface.**

At a high level, someone needs to provide three things to the backend:

| Setting | Meaning |
| --- | --- |
| **Enabled** | A switch turning the Azure AI runtime on (`AzureAI:Enabled = true`) |
| **Endpoint** | The URL of your Azure OpenAI or Azure AI Foundry resource |
| **Model** | The model/deployment name to use |
| **API Key** | The secret key for the endpoint (kept out of source control) |

These are supplied via the backend's `appsettings.Development.json` file and/or environment variables such as `AZUREAI__ENDPOINT`, `AZUREAI__MODEL`, and `AZUREAI__APIKEY`. After they are set, the backend is restarted and chat begins returning real answers.

### How to confirm it worked

1. Open the **Settings** page (gear icon in the sidebar).
2. In the **Environment** section, look for **Azure AI Enabled**. It should read **Yes**, with the endpoint and model shown beneath it.
3. In the **Environment Variables** section, `AzureAI__Enabled` should read `true`, and `AzureAI__ApiKey` should show a masked value (dots), confirming the key is present.
4. Go to the **Playground** and send a message — you should now see a streaming reply instead of the setup notice.

If chat still shows the setup message, see [Troubleshooting → "Azure AI is not configured"](../troubleshooting/common-errors.md#azure-ai-is-not-configured).

## Optional: enabling search and knowledge-base tools

Some tools also need configuration before they return real data:

- **Bing Web Search** and **Brave Web Search** each need an endpoint and API key.
- **Knowledge Base Lookup** needs an Azure AI Search endpoint, key, and index name.

Until configured, these tools appear in the catalog but are shown as **Disabled** (the app detects the missing configuration). A developer supplies the values the same way as the Azure AI settings. You can then choose which provider powers search on the [Settings](03-navigation.md) page. See [Core Workflows → Choose which provider powers a tool](../user-flows/core-workflows.md#workflow-8-choose-which-provider-powers-a-tool).

## Summary

- No login, no accounts, one implicit local-user role with full access.
- Open `http://localhost:5173` and you are ready.
- The interface works immediately; **live AI chat and certain tools require a one-time backend configuration** by a developer.
- Keep the app on `localhost` — there is no built-in protection against other users.

Next: learn your way around in [Navigation & Layout](03-navigation.md).
