---
name: fix-bug
description: Fix a defect in this repository with a failing test first. Use for any bug report, wrong number or failing check.
---

1. Reproduce it with the smallest input. For a wrong number, reproduce it as SQL rows or a conformance case.
2. Write the failing test at the lowest level that shows it, and see it fail for the right reason.
3. Find the cause, not the symptom. Search for the same mistake elsewhere and list every place.
4. Fix it at the cause. If tenant data could have leaked or events were lost, say so first in the report.
5. Never change an existing assertion to get green. If one is wrong, explain why before touching it.
6. Run `scripts/check.sh`. Commit the test and the fix together.
