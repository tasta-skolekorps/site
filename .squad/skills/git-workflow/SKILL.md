---
name: "git-workflow"
description: "Git workflow for this repo: branch from main, PR to main, squash merge, no dev branch"
domain: "version-control"
confidence: "high"
source: "team-decision"
---

## Context

Project override of Squad's bundled `git-workflow` skill. `docs/workflow.md` is the source of truth; if this file and that one differ, follow `docs/workflow.md`.

## Rules

- `main` is the only long-lived branch. There is no `dev`, `preview` or `insiders` branch.
- All changes, code and docs, go via PR to `main`. Never push directly to `main`.
- Every change starts as a GitHub issue. Keep PRs small, one issue each.
- Every issue gets both GitHub's Type field (`--type`) and exactly one `type:*` label. See the mapping in [docs/workflow.md §3](../../../docs/workflow.md#3-issue-driven-development).
- Branch name: `squad/{issue-number}-{slug}`, e.g. `squad/23-member-login`, `squad/41-swap-accept-409`, `squad/7-swa-provisioning`. The issue type is shown by its Type field and `type:*` label, not the branch name.
- Commits: English, imperative ("Add member login endpoint"). Conventional Commits prefixes are optional.
- PR title: same as the issue title.
- PR body: use the `pr` skill. Start with `Closes #N` (or `Refs #N` for partial work), then Summary / Evidence / Merge Danger.
- Squash merge only. A merge to `main` deploys.

## Issue Work

```bash
git fetch origin main
git switch -c squad/23-member-login --no-track origin/main

# Stage only the files changed for this issue, then inspect them
git add -- path/to/changed-file
git diff --cached
git commit -m "Add member login endpoint"

git push -u origin squad/23-member-login
gh pr create --base main --title "<issue title>" --body-file <file>
```

After the PR is merged:

```bash
git switch main
git pull origin main
git branch -D squad/23-member-login   # -d refuses after a squash merge
```

GitHub deletes the remote branch on merge.

## Parallel Issues

Use one worktree per issue, each branched from `origin/main`:

```bash
git fetch origin main
git worktree add ../site-23 -b squad/23-member-login --no-track origin/main
```

After merge, run `git worktree remove ../site-23`, then delete the local branch as above. In `.squad/` state files, append only; never rewrite or reorder entries in a worktree.
