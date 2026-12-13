# Visibeam.Tracker

**Purpose.** The browser script. TypeScript, bundled to `src/Visibeam.Collector/Assets/tracker.js`, which the collector serves with the
global name and collection path from its configuration. `npm run build` fails above 3 KB gzipped. `tracker.vitals.js` and `tracker.errors.js` are
loaded by it from beside its own address (`beam.vitals.js`), only when asked for; their limits are 2 and 2.5 KB. `tracker.recorder.js` (32 KB, rrweb inside) is fetched when the collector's answer to a view invites it, and starts once the page has loaded and is idle.

```html
<script defer src="https://collect.example/beam.js" data-site="SITE-ID"></script>
```

| Attribute | Meaning |
|---|---|
| `data-host` | Collector address, if it differs from the script's |
| `data-auto="false"` | Nothing automatic |
| `data-views="false"` | No automatic page views; clicks are still tracked |
| `data-do-not-track="true"` | Respect Do Not Track and Global Privacy Control |
| `data-domains="a.example,b.example"` | Only on these hostnames |
| `data-drop-query`, `data-drop-hash` | Remove that part of every address |
| `data-tag`, `data-visitor` | Tag, or identity, for every event |
| `data-salt`, `data-salt-rotation` | Client salt (`hourly`, `daily`, `monthly`), if the installation allows it |
| `data-before-send="name"` | Global function that edits or cancels a payload, also asynchronously |
| `data-vitals="true"` | Measures LCP, INP, CLS, FCP and TTFB of every view (ADR-0010) |
| `data-errors="true"` | Reports uncaught errors, rejected promises and what `report` is given |
| `data-release`, `data-environment` | Stands on every error |
| `data-credentials` | Fetch credentials mode, `omit` by default |

Errors are reported by code with `report(error, { tags, release, environment, fingerprint })`; without `data-errors` it does nothing. At most 20 errors a
minute leave a page, the same object once a second, and none for a minute after the collector answers 429.

The same settings can come from `window.<global>Config` in camel case. The API is `track(name, properties)`, `view(page)` and
`identify(id, properties)`. Calls made earlier can wait in `window.<global> = { q: [] }`. In HTML: `data-track="signup" data-track-plan="pro"`.
A visitor opts out with `localStorage.setItem('<global>.off', '1')`.

**Recording** is switched on in the settings of the site, not here (ADR-0014). `data-no-record` leaves an element out, `data-mask` hides its text at the moderate
level. `src/recorder/cleaning.ts` holds the list of what may leave the browser; every change to it needs a secret in `recorder.spec.ts` that proves it.
`node recorder-cost.ts` in `tests/browser` measures the cost for a busy page.

**Invariants.** No cookies and nothing written to storage. An event id is created once and reused for every retry. Bodies are sent as plain
text, so browsers send no preflight request. A view restored from the back-forward cache counts as a view.

**Tests.** `scripts/test-tracker.sh`: Chromium and WebKit on this machine, Firefox in the Playwright container, because Firefox builds do
not start on macOS 27.
