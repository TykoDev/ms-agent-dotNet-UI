# Pull Request

## Summary

What does this PR change and why? One logical change per PR.

Closes #<issue-number>

## Type of change

- [ ] Bug fix
- [ ] New feature
- [ ] Refactoring (no behavior change)
- [ ] Documentation
- [ ] Dependency update
- [ ] Tooling / config

## How was this verified?

Required local verification (there is no CI — run these before pushing; frontend first, because `frontend/dist` is embedded in the package):

- [ ] `pnpm lint` && `pnpm build` (in `frontend/`)
- [ ] `dotnet build NetAgentDevUI.sln -c Release`
- [ ] `dotnet pack src/NetAgentDevUI/NetAgentDevUI.csproj -c Release` (when the package or SPA changed)
- [ ] ran `samples/MinimalMafHost` and hit `/dev-ui` (when the package or SPA changed)

Manual smoke tests for affected paths (see [docs/guides/run-tests.md](../docs/guides/run-tests.md)):

<!-- Describe what you exercised, e.g. "created an agent via UI, chatted with streaming + stop" -->

## Documentation

- [ ] Docs updated (`docs/reference/*` for endpoints/config/deps, guides where behavior changed) — or not needed
- [ ] `CHANGELOG.md` entry added under `[Unreleased]` — or not needed

## Security checklist

- [ ] No secrets in code or config (keys via env vars / gitignored local settings only)
- [ ] New inputs validated; new outbound HTTP has timeouts and graceful failure
- [ ] No new unauthenticated mutation surface without an issue documenting the decision
