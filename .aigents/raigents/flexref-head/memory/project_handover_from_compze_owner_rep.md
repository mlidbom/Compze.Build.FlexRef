---
name: handover-from-compze-owner-rep
description: "2026-12-19: flexref-head took Compze.Build.FlexRef over from compze-owner-rep; what came with it, what stayed, what was open"
metadata:
  type: project
---

Magnus made flexref-head FlexRef's head on 2026-12-19, on topic
[Welcome flexref-head](cloyt:topic?id=d8c62da65fc643a58ec84794740edcbf). compze-owner-rep briefed it the same morning.

- **Came with it:** FlexRef's main branch, releases and haigents. Nothing was in flight: no pow, haigent or release.
  v0.8.8 is the latest release, and Compze pins it.
- **compze-owner-rep's FlexRef topics** were all closed/done at the handover, so none was moved: the nuget.org API key,
  the shared feed, the sync of a removed project's reference (0.8.4), 0.8.2's release, and FlexRef.props looking
  modified.
- **Stayed with compze-owner-rep:** Compze, FlexRef's one consumer, and Compze.Build.InternalizedSourceReferences,
  which nothing builds or releases.
- **Known, not FlexRef defects:** Compze's project files disagree in indentation (0.8.8 keeps each file's, so nothing
  flips them); a csproj-direct build of Compze regenerates obj assets in ProjectReference mode and breaks NCrunch's
  Compze.Core builds (Compze's shared memory `project_ncrunch_flexref_assets_context.md`).
- **Compze references Utilities' and DbPool's packages at explicit versions,** not as flex references, since the sync
  broke a flex reference whose project left the repository (fixed in 0.8.4).

**Why:** what the handover settled, so that a later question about ownership or old work is answered without asking
compze-owner-rep again.

**How to apply:** a FlexRef item that turns up at compze-owner-rep, now compze-head, comes to flexref-head; see
[[pushing-a-branch-needs-no-clearance]] for the standing word on pushes.
