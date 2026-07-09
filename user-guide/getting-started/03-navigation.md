# Navigation & Application Layout

This page is a complete guide to moving around NetAgentDevUI: the overall shell, the sidebar and header, how the layout responds to screen size, and its accessibility and keyboard behavior.

## Layout overview

Every screen in the app shares the same frame ("shell"), which has three parts:

```
┌────┬─────────────────────────────────────────────┐
│    │  HEADER:  Page title      🌙  A   ?          │
│ S  ├─────────────────────────────────────────────┤
│ I  │                                             │
│ D  │                                             │
│ E  │            MAIN CONTENT AREA                 │
│ B  │        (the current page renders here)      │
│ A  │                                             │
│ R  │                                             │
│    │                                             │
└────┴─────────────────────────────────────────────┘
```

1. **Left sidebar** — a slim, dark, icon-only navigation rail down the full height of the window. It is always visible and never scrolls away.
2. **Header bar** — a fixed strip across the top of the content area showing the current page name on the left and utility controls on the right.
3. **Main content area** — the large scrollable region where the selected page appears.

There is **no footer** and **no top menu bar** beyond the header described above.

## The left sidebar (primary navigation)

The sidebar is the main way you switch between the five areas of the app. It contains, from top to bottom:

- **The logo** at the very top. Clicking it takes you **Home**, which redirects to the Playground.
- **Five navigation icons**, each linking to one area. The icon for the page you are currently on is highlighted with a **blue background**; the others are grey and lighten when you hover.

| Order in sidebar | Icon | Label (destination) | Route | Takes you to |
| --- | --- | --- | --- | --- |
| 1 | Branch / merge | Workflows | `/workflows` | The workflow catalog and visualizer |
| 2 | Play circle | Playground | `/playground` | The live chat screen |
| 3 | People | Agents | `/agents` | The agent list and editor |
| 4 | Wrench | Tools | `/tools` | The tool catalog |
| 5 | Gear | Settings | `/settings` | The environment & providers screen |

> **Note:** The icons are **not labeled with text** in the interface — hover or refer to this table until you recognize them. The order in the sidebar (Workflows first) differs from the "home" page: opening the app or clicking the logo always lands you on the **Playground**, not Workflows.

### Visibility logic

**Navigation is capability-driven, not role-driven.** There are no admin-only or role-gated navigation items — the app has a single local-user role (see [Account Setup](02-account-setup.md#user-roles)). Instead, when the app starts it asks the server which features it supports, and the sidebar shows **only the sections the server enables**:

- On the **full standalone dev app**, all five icons appear — this is what the rest of this guide assumes.
- On **minimal hosts** (when the UI is embedded in a team's own server), sections the server doesn't support — typically Tools, Workflows, and Settings — are **hidden entirely**, leaving just the Playground and Agents. This is expected, not an error (see [Troubleshooting](../troubleshooting/common-errors.md#the-sidebar-is-missing-sections-i-expected)).

The Playground is always available.

## The header bar (utility controls)

The header spans the top of the content area. It shows:

**On the left:** the **name of the current page**, matching the area you are in (e.g., "playground", "agents", "workflows", "tools", "settings"). This updates automatically as you navigate.

**On the right:** three utility controls, in order:

| Control | Appearance | What it does |
| --- | --- | --- |
| **Theme toggle** | Moon icon (dark mode) or sun icon (light mode) | Switches the whole app between dark and light color themes. Your choice is remembered in your browser. |
| **Text-size toggle** | A large **A** (normal) or small **a** (compact) | Switches content between normal and small text size. Also remembered in your browser. |
| **Help** | Question-mark-in-circle icon | Opens the Microsoft Agents Framework documentation on GitHub in a **new browser tab**. |

Both the theme and text-size choices are **persisted per browser** — close and reopen the app and your preferences stick. They apply instantly with no page reload. See [Edge Cases → Personalizing the interface](../user-flows/edge-cases.md#personalizing-theme-and-text-size).

## Dashboards and landing pages

### What you see immediately after opening the app

There is no separate "dashboard" screen. The app's landing page is the **Playground** (the chat screen). On first open you will see:

- The **Realtime playground** panel on the left, with an **agent selector** already set to the sample *Jack Sparrow* agent and an empty conversation prompting you to *"Send a prompt to begin a new conversation."*
- The **Logs & Telemetry** debug panel on the right (on wide screens) or below the chat (on narrow screens), showing a connection-status badge and any activity logs.

### The closest thing to a dashboard: the Settings page

If you want a **summary view** of the whole system, open **Settings**. Its **Environment** section shows:

- **Backend base URL** and **frontend build** information.
- **Model endpoint** status (Configured / Not configured) with the endpoint and model when configured.
- **Snapshot Generated** — when the summary was captured.
- Three large **count tiles** — **Agents**, **Workflows**, and **Tools** — showing how many of each exist. Each tile is **clickable** and opens a detail list of those items.

This is the best at-a-glance overview of what the system currently contains.

## Responsive behavior (desktop vs. narrow screens)

The app is designed for a **desktop browser** but adapts to width:

- **The sidebar and header stay fixed** at all widths; the icon rail does not collapse into a hamburger menu.
- **The Playground** uses a **two-column layout on wide screens** (chat on the left, the debug panel on the right). On narrower screens the debug panel **moves below** the chat so both remain usable in a single column.
- **The Agents and Tools pages** show cards in a **multi-column grid** that reduces to fewer columns (down to one) as the window narrows.
- **The Workflows page** places the catalog and visualizer **side by side on wide screens** and **stacks them** on narrow ones.
- **Forms and modals** use responsive two-column field layouts that collapse to a single column on small screens.

The app is best used at a typical laptop/desktop width or wider; very narrow (phone-sized) windows work but are cramped.

## Accessibility and keyboard navigation

- **Keyboard navigation:** You can move between interactive elements with **Tab** / **Shift+Tab** and activate buttons and links with **Enter** or **Space**, following standard browser behavior. Form fields, dropdowns, checkboxes, and buttons are all reachable this way.
- **Labels for icon-only controls:** The logo, theme toggle, text-size toggle, help link, and modal close buttons carry descriptive accessibility labels (e.g., "Switch to light theme," "Open documentation," "Close modal") so screen readers announce them even though they show only icons.
- **Tooltips:** The theme and text-size toggles show a hover tooltip describing their current state and what a click will do.
- **The chat input has a special key behavior:** In the Playground message box, **Enter inserts a new line** and **Shift+Enter sends** the message. This is the reverse of many chat apps — see [Core Workflows](../user-flows/core-workflows.md#workflow-1-chat-with-an-agent) and [Logic & Rules](../ui-ux-reference/logic-rules.md#chat-input-and-sending).
- **Modals:** Dialog windows (for creating/editing agents and tools) open centered over a dimmed backdrop. Close them with the **✕** button or the **Cancel** button. Note that they do **not** currently close by pressing **Escape** or by clicking the dimmed background — use the provided buttons.

## Navigation cheat sheet

| I want to… | Do this |
| --- | --- |
| Go home / to chat | Click the **logo** or the **Playground** (play) icon |
| Build or edit an agent | Click the **Agents** (people) icon |
| Manage capabilities | Click the **Tools** (wrench) icon |
| Explore multi-step recipes | Click the **Workflows** (branch) icon |
| Check configuration / counts | Click the **Settings** (gear) icon |
| Change dark/light theme | Click the **moon/sun** icon in the header |
| Make text bigger/smaller | Click the **A / a** icon in the header |
| Open external docs | Click the **?** icon in the header |

Next: put it all together in [Core Workflows](../user-flows/core-workflows.md).
