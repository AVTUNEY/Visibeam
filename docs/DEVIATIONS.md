# Intentional differences from the reference

Each entry says what differs, why, and the test that pins our behaviour. New entries are **proposed** until the owner approves them;
work continues meanwhile. Capability decisions (dropped rows) are in `docs/parity/`.

| # | Area | the reference, version 3.5.1 | Visibeam | Why | Pinned by | Status |
|---|---|---|---|---|---|---|
| D1 | Visit boundary | A visit is tied to the clock hour of the request. The 30-minute limit counts from the visit's start, needs a token held by the open page, and is not applied to events sent with a timestamp | 30 minutes without activity, applied by the server to every event | A person reading from 10:55 to 11:05 makes one visit, not two; a person active for 40 minutes makes one visit | `VisitAssignerTests`, case `visits/hour-boundary` | proposed |
| D2 | Session after identify | Needs the client token; without it the same person counts as two visitors | Applied by the server to every event (ADR-0003) | The same traffic gives the same numbers whichever client sends it | `SessionResolverTests`, case `identity/mid-visit-no-token` | proposed |
| D3 | First account | `admin` with a known password | Owner created on first run with a one-time code | Security | `SetupTests` | approved (brief) |
| D4 | Returning errors | A resolved issue stays resolved when the error returns | It reopens | A silent regression is the failure this feature exists to show | M5 | proposed |
| D5 | Vendor telemetry and update checks | Sent unless switched off | None | Privacy | none needed | proposed |
| D6 | Salt period start | The server's local time zone | UTC | Two servers in different zones must give the same session | `SaltPeriodTests` | proposed |
