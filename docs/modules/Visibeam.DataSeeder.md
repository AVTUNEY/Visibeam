# Visibeam.DataSeeder

**Purpose.** Made-up data. `demo` fills a workspace with three believable sites, about 13 months and 900,000 events, through the real event
writer, with web vitals for half of the views and a few kinds of errors (`DemoMonitoring`). `bulk` writes tens of millions of events straight into the tables for performance work.

```bash
export Database__OwnerConnection="Host=localhost;Port=5433;Database=visibeam;Username=postgres;Password=local-owner"
export Database__CollectorConnection="Host=localhost;Port=5433;Database=visibeam;Username=visibeam_collector;Password=local-collector"
dotnet run --project tools/Visibeam.DataSeeder -c Release -- demo --workspace "Demo" --create true --share true
```

| Option | Meaning |
|---|---|
| `--workspace`, `--create true` | Name of the workspace; create it and its sites if missing |
| `--share true` | Wait until the installation has an owner, then make them a member |
| `--sites shop=<id>,product=<id>,magazine=<id>` | Use these sites instead |
| `--seed`, `--until`, `--months` | Same values, same data |
| `--events`, `--workers` | For `bulk` |

**Invariants.** A site that already has events is refused, so the demo can run again without doubling anything. No accounts are created.
