# ADR-0013: Issue-driven development with linked PRs

Status: Proposed · Date: 2026-12-16

## Context

User requirement: use issues to specify features and link them to PRs. The repo already has `type:*`, `priority:*`, `go:*` and `release:*` labels from Squad.

## Decision

- Every feature, bug and spike is a GitHub issue created from a template (feature/bug/spike/epic) with acceptance criteria and required tests.
- Every issue has both GitHub's Type field and one `type:*` label ([mapping](../workflow.md#3-issue-driven-development)).
- Epics per roadmap phase with GitHub sub-issues; milestones = phases.
- Branch `squad/{issue-number}-{slug}`; PR body contains `Closes #N`; one issue per PR; squash merge.
- Reuse existing labels; add `area:*` and `feature:*` labels ([workflow.md §3](../workflow.md#3-issue-driven-development)).
- Initial backlog in [workflow.md §5](../workflow.md#5-proposed-initial-backlog) – created only after Leif approves the plan.

## Alternatives

- GitHub Projects board on top – optional, can be added without changing this ADR.
- Free-form PRs without issues – loses traceability; rejected.

## Consequences

- Acceptance criteria in issues become the source for integration/E2E test cases.
- `release:*` labels from Squad are not needed with continuous deployment; leave unused or delete (Leif's call).
