# Squad Decisions

## Active Decisions

### 2026-12-23: Always use the `pr` skill for PR bodies
**By:** Leif Bjarte Johansson (via Copilot)
**Status:** Accepted
**What:** Always use the `pr` skill (`.agents/skills/pr/SKILL.md`) when writing a PR body. The body still starts with `Closes #N` (or `Refs #N` for partial work), with the skill's Summary / Evidence / Merge Danger sections below. This replaces the PR description template in `.squad/templates/issue-lifecycle.md`.
**Why:** User request. The issue reference stays first because `docs/workflow.md` requires it for linking and auto-closing.

### 2026-12-23: Branch from `main` and open PRs against `main` only
**By:** Leif Bjarte Johansson (via Copilot)
**Status:** Accepted
**What:** All changes, code and docs, branch from `main` and go via PR to `main`, squash-merged. There is no `dev`, `preview` or `insiders` branch. Name branches `squad/{issue-number}-{slug}` (e.g. `squad/23-member-login`), Squad's own naming rule. Follow `docs/workflow.md` and `.squad/skills/git-workflow/SKILL.md`; their `main`-only, squash-merge and PR-body rules override Squad's bundled `git-workflow` skill, `.github/agents/squad.agent.md` and `.squad/templates/` wherever those differ.
**Why:** Squad's bundled skill describes Squad's own `dev`-first release model, which conflicts with this repo's trunk-based workflow. `squad upgrade` restores that bundled skill, so the rule is recorded here as well.

## Governance

- All meaningful changes require team consensus
- Document architectural decisions here
- Keep history focused on work, decisions focused on direction
