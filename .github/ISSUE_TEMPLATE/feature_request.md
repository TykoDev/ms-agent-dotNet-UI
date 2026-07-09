---
name: Feature request
about: Suggest an idea or improvement
title: "[Feature] "
labels: enhancement
assignees: ''
---

## Problem

What can't be done today, and who needs it? ("As a developer testing agents locally, I can't …")

## Proposed solution

What you'd like to happen. If you have a design in mind, sketch it:

- Components touched (backend controller/service, frontend view/store, samples)
- New/changed API surface (routes, DTOs, SignalR events)
- New configuration keys (and their env-var form, e.g. `SECTION__KEY`)
- State: in-memory / file-backed / external

## Alternatives considered

Other approaches and why they fall short.

## Scope check

This project is a **local development UI** for the Microsoft Agents Framework (see [development planning guidelines](../../docs/guides/development-planning.md)).

- [ ] This fits the local-dev-tool scope
- [ ] This has security implications (new endpoints, disk writes, outbound calls) — described above
- [ ] This triggers billable external calls — opt-in via configuration, default off

## Additional context

Mockups, links, examples from other tools.
