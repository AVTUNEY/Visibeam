---
name: verify-metrics
description: Prove that Visibeam's numbers are right by comparing with the reference product. Use after changing collection, storage, a report or a metric definition.
---

1. Run the self-test first: `dotnet test --project tests/Visibeam.Conformance -c Release -- --filter-trait "Category=HarnessSelfTest"`.
   It compares the reference with itself and must report zero differences. If it does not, fix the harness, nothing else.
2. Run the comparison; limit it with `CONFORMANCE_CASES=<folder>/`.
3. For each difference, decide by the definition in `docs/metrics.md` which side is right, working it out by hand from the case's events.
4. Ours wrong: use `fix-bug`. Theirs wrong, or a deliberate difference: add a **proposed** entry to `docs/DEVIATIONS.md`,
   name it in the case under `deviations`, and pin our value under `expected`.
5. Never mask a field, round a value or drop an event to remove a difference.
6. Report cases run, differences found, and every deviation used.
