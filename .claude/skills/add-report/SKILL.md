---
name: add-report
description: Add an analytics report end to end in this repository: metric definition, SQL, conformance case, page. Use for any new or changed report or metric.
---

1. Find the row in `docs/parity/` and read the reference query and its tests there. Write the definition in `docs/metrics.md`
   first: what is counted, distinct by what, which event kinds, how ranges, time zones and nulls behave.
2. If the reference looks wrong, do not copy it. Add a **proposed** entry to `docs/DEVIATIONS.md` and a test that pins our behaviour.
3. Add `src/Visibeam.Analytics/<Report>/<Report>Query.cs` and `<Report>Result.cs`. Take a `TenantSession` and a `ReportScope`.
   Build conditions with `FilterSql`; interpolate nothing from input.
4. Test on real PostgreSQL in `tests/Visibeam.Analytics.Tests/<Report>/`: empty site, one event, filters, a range edge,
   a daylight-saving change, and a second workspace whose data must not appear.
5. Add cases in `tests/Visibeam.Conformance/cases/<report>/` and map both products in `Reports/`. Run them.
6. Build the page with `add-ui-component` rules. Every number drills down to the sessions behind it.
7. Check the plan on the large dataset with `explain (analyze, buffers)`. Over 500 ms at p95 for 30 days needs an index or a rollup.
8. Update the parity row, `docs/modules/`, and the plan. Run `scripts/check.sh`.
