---
name: pushing-a-branch-needs-no-clearance
description: "Pushing a work branch to FlexRef's GitHub origin needs no one's clearance; opening a PR does"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 58a2a2c5-d946-465c-9aa6-1fda908e4955
  modified: 2026-12-19T07:05:19.265Z
---

Pushing a work branch to origin on GitHub is always fine, without asking: it is the standing exception to "nothing on
GitHub changes without asking". Opening a pull request is a GitHub change and needs clearance.

**Why:** compze-owner-rep, which then owned Compze.Build.FlexRef, said so on 2026-12-05, after a haigent held back its
branch to avoid an unasked-for GitHub change. flexref-head, FlexRef's head since 2026-12-19, keeps it.

**How to apply:** push your branch when it helps, such as to share or back up work. A branch push alone runs no CI: start
CI on it with `gh workflow run ci.yml --repo mlidbom/Compze.Build.FlexRef --ref <branch>`, no PR needed.
