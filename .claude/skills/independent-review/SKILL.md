---
name: independent-review
description: Skeptical review of a milestone or branch by someone who did not write it. Run in a fresh subagent before accepting any milestone.
---

Read `CLAUDE.md`, `docs/PLAN.md` and the milestone's exit criteria. Assume the author is wrong until shown otherwise. Do not fix anything.

1. **Isolation.** Try to read and write another workspace's data through every new endpoint, page, share link, export and tool.
   Look for connections that bypass `TenantSession` and tables without a policy.
2. **Events.** Look for a path where an acknowledged event is lost, or a retry is counted twice: full queue, database down, shutdown.
3. **Metrics.** Work out expected values by hand for new events the author did not cover. Write new conformance cases and run them.
4. **Tests.** Check with `git diff` that no assertion was weakened, skipped or deleted and no deviation hides a bug.
5. **Claims.** Run the commands in the report yourself and compare the output with what was reported.
6. **Interface.** Open the pages. Look for dead buttons, invented numbers, missing states, console errors and keyboard traps.
7. **Maintainability.** Judge against `docs/CODING.md`: direction, names, duplication, file limits, comments, module docs.

Return findings ranked by severity, each with file and line, how to reproduce it, and what it breaks.
