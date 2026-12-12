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
| D7 | Channel matching | Looks for the text anywhere, so `target.com` and `netflix.com` count as social (`t.co`, `x.com`) and `raid=1` counts as paid (`aid=`); a paid medium must start with a lower-case `p` | Whole domain labels, whole parameter names, case ignored everywhere | The reference puts visitors in the wrong channel | `ChannelClassifierTests` | proposed |
| D8 | Entry and exit filters | Match any page view with that path | Match the first or last page of the visit | The label says entry page, and that is what people expect | M2 | proposed |
| D9 | Explicit time, address and user agent | Accepted from anyone | Only when the installation allows it | Anyone could otherwise write history or choose an address for any site | `EventFactoryTests` | proposed |
| D10 | Client address | The first address in any known header, unless proxies are configured | Headers count only when the connection comes from a trusted proxy | Any visitor could otherwise choose an address | `ClientAddressResolverTests` | proposed |
| D6 | Salt period start | The server's local time zone | UTC | Two servers in different zones must give the same session | `SaltPeriodTests` | proposed |
| D11 | Return from the back-forward cache | Not counted | Counted as a view, like a full reload of the same page | Whether a browser kept the page in memory must not change the numbers | browser test to be added in M1 | proposed |
| D12 | Quick successive navigations | One view is lost and the next is sent twice | Each address is sent once | Wrong counts | `navigation.spec.ts` | proposed |
