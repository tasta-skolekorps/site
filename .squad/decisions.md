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

### 2026-12-23: Set the GitHub Type field in addition to the `type:*` label
**By:** Leif Bjarte Johansson (via Copilot)
**Status:** Accepted
**What:** Every issue gets both GitHub's Type field and exactly one `type:*` label. They map one to one: `type:feature` to `Feature`, `type:bug` to `Bug`, `type:spike` to `Spike`, `type:epic` to `Epic`, `type:chore` to `Chore` and `type:docs` to `Docs`. The built-in `Task` type is not used. See `docs/workflow.md` section 3 for commands.
**Why:** User request. Leif asked for the Type field to be used in addition to labels and added the missing org issue types; Copilot proposed the four names and the one-to-one mapping.

### 2026-12-23: Keep the project board Status in step with issue work
**By:** Leif Bjarte Johansson (via Copilot)
**Status:** Accepted
**What:** Whoever starts an issue (agent or person) sets its Status in the "Tasta skolekorps website" project to `In Progress` before the first edit. If work stops without finishing, set it back to `Todo`. After reopening, set `In Progress` if work resumes at once, otherwise `Todo`. Closing sets `Done` automatically; check it and fix it if not. Agents set Status with the `projects_write` tool from the `github-projects` MCP server when it is available and fall back to `gh project item-edit`; people use `gh`. See `docs/workflow.md` section 3 for commands. This overrides the `status:in-progress` label step in Squad's bundled `git-workflow` skill.
**Why:** User request. GitHub's built-in automations do not cover work that starts before a linked PR exists, or reopened issues. MCP comes first for agents because it is a structured call that needs no shell; `gh` stays as the fallback because it works without signing in to the MCP server. A GitHub Action was considered and declined for now because it needs a token or GitHub App with access to the org project.

### 2026-12-23: API scales to zero during development
**By:** Leif Bjarte Johansson (via Louis)
**Status:** Accepted
**What:** `minReplicas = 0` for the API during development (`maxReplicas` stays 1); cold starts are accepted. Set it back to 1 before go-live (cutover, #32; first step of the cutover plan in ADR-0007). This temporarily overrides "Delay is not ok, keep APIs running", which still applies to production.
**Why:** Save money. The AppHost has no development/production switch for deployments, so the value is changed directly.

## Governance

- All meaningful changes require team consensus
- Document architectural decisions here
- Keep history focused on work, decisions focused on direction
