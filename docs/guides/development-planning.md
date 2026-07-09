# Development Planning Guidelines

Instructions and guidelines for planning, executing, and finishing development work on NetAgentDevUI.

## Planning process

### Feature request evaluation

New work should be weighed against what this project *is*: a **local development UI for the Microsoft Agents Framework**. Evaluation criteria, in order:

1. **Fit** — does it help developers build/test/inspect agents, tools, or workflows locally? Features that turn the tool into a hosted product (multi-user, tenancy) are out of scope unless paired with the [production hardening work](deploying-to-production.md).
2. **Security posture** — does it widen the unauthenticated surface, write to disk, or make new outbound calls? If yes, it needs explicit design review (see checklist below).
3. **State model** — does it need persistence? Agents/tools are deliberately in-memory today; anything requiring durability should follow the workflow catalog's file-backed pattern or propose a storage design first.
4. **Cost** — does it trigger billable Azure/search calls? Must be opt-in via configuration, defaulting off (the `AzureAI:Enabled=false` pattern).

### Technical design template

For non-trivial features, open an issue (use the feature request template) covering:

```markdown
## Problem
What can't be done today, and who needs it?

## Proposed design
- Components touched (backend controller/service, frontend view/store, samples)
- New/changed API surface (routes, DTOs, SignalR events)
- New configuration keys (naming: Section:Subsection:Key, env override SECTION__SUBSECTION__KEY)
- State: in-memory / file-backed / external

## Alternatives considered

## Security & cost notes
```

### Implementation planning

Break work into PR-sized steps that each keep the build and lint green. The natural seams in this codebase:

1. Backend model/DTO + service (interface first — everything is DI'd by interface).
2. Controller endpoint + registration in `Program.cs`.
3. Frontend `api.service.js` function → Pinia store action → view.
4. Sample data / docs updates.

A step is **ready for development** when: the API shape is agreed, config keys are named, and the acceptance behavior is written down (what a smoke test proves).

## Development guidelines

### Code review process

- Every change lands via PR against `main`; keep PRs to **one logical change**.
- Reviewers check: correctness, fit with existing patterns (records for DTOs, interface-based singletons, ad-hoc `IConfiguration` reads), security impact, and that docs were updated.
- Local verification (build + lint + frontend build) must be green before review effort is spent.
- Author responds to every comment; resolve or discuss, don't silently ignore.

### Testing expectations before PR submission

Run the full local verification pass from [Run Tests](run-tests.md):

- `dotnet build` both projects (Release), `pnpm lint`, `pnpm build`.
- Manual smoke tests for every runtime path the change touches (the guide has a per-change-type checklist).
- If you add test infrastructure, wire it into the local verification sequence in the same PR.

### Documentation requirements

A feature is not done until its documentation is:

- **New endpoint** → [reference/api-endpoints.md](../reference/api-endpoints.md) + data model updates.
- **New config key/env var** → [reference/environment-variables.md](../reference/environment-variables.md) + `appsettings.Development.Example.json`.
- **New command/script** → [reference/commands-scripts.md](../reference/commands-scripts.md).
- **New dependency** → [reference/dependencies.md](../reference/dependencies.md) with a one-line justification.
- **Behavioral change** → `CHANGELOG.md` under `[Unreleased]`.

## Best practices

### Performance

- Chat streaming is the hot path: keep per-delta work in `MafAgentRuntime` and `chat.store.handleDelta` minimal; never buffer whole responses before forwarding.
- Tool executors run inside a live stream — respect the existing timeouts (10s page fetch, 20k char truncation) and result caps (1–10) when adding executors.
- Frontend views are lazy-loaded routes; keep new heavy dependencies inside the view that needs them so the initial bundle stays small.

### Security checklist (per PR)

- [ ] No secrets in tracked files (keys only via env vars / gitignored local settings).
- [ ] New inputs validated (follow the controllers' explicit `BadRequest` guard style).
- [ ] New outbound HTTP: timeout set, failure handled gracefully (providers fail soft with empty results), URL construction injection-safe.
- [ ] Anything rendering model output in the UI is XSS-safe (no `v-html` on raw model text).
- [ ] Secrets surfaced through `/api/settings` go through the masking in `EnvironmentSnapshotService`.

### Accessibility & internationalization

- Keep the existing patterns: semantic buttons/labels, visible focus states, and the theme/font-scale toggles working in both light and dark (`data-theme` on `<html>`).
- No i18n framework is in place; UI strings are English. Avoid hardcoding locale-sensitive formats where `Intl` APIs are available.

## Definition of Done

A change is **done** when all of the following hold:

- [ ] Code complete, following `.editorconfig` and existing idioms (see [AGENTS.md](../../AGENTS.md) §4 for canonical patterns).
- [ ] Local verification green: both .NET builds, `pnpm lint`, `pnpm build`.
- [ ] Manual smoke tests for affected paths pass and are noted in the PR description.
- [ ] Documentation updated per the matrix above; `CHANGELOG.md` entry added.
- [ ] Security checklist reviewed; no new unauthenticated mutation endpoint without an issue documenting the decision.
- [ ] PR approved by a code owner (see `.github/CODEOWNERS`).
- [ ] Post-merge: if the change affects startup or configuration, boot the backend once from a clean clone to confirm first-run behavior.
