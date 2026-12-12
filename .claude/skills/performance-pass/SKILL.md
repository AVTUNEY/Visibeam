---
name: performance-pass
description: Measure and improve collector throughput or report latency in this repository. Use when a target is missed or before a release.
---

1. Build Release. Use the 50-million-event dataset (`tools/Visibeam.DataSeeder`) and `tests/load`. Close other heavy processes.
2. Targets: collector 2,000 events/s with p99 under 50 ms; overview queries for 30 days under 500 ms at p95.
3. Run three times after a warm-up. Record machine, versions, throughput, p50/p95/p99, CPU, memory and allocations in `docs/performance.md`.
4. Reports: read `explain (analyze, buffers)` before touching anything. Collector: use `dotnet-trace` and `dotnet-counters`.
5. Change one thing at a time and keep it only if the numbers improve and conformance still passes.
6. Report misses as misses, with the measured value.
