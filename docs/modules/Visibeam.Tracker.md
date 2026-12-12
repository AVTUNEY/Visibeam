# Visibeam.Tracker

**Purpose.** The browser script. TypeScript, bundled to `src/Visibeam.Collector/Assets/tracker.js`, which the collector serves with the
global name and collection path from its configuration. `npm run build` fails above 3 KB gzipped.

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
| `data-credentials` | Fetch credentials mode, `omit` by default |

The same settings can come from `window.<global>Config` in camel case. The API is `track(name, properties)`, `view(page)` and
`identify(id, properties)`. Calls made earlier can wait in `window.<global> = { q: [] }`. In HTML: `data-track="signup" data-track-plan="pro"`.
A visitor opts out with `localStorage.setItem('<global>.off', '1')`.

**Invariants.** No cookies and nothing written to storage. An event id is created once and reused for every retry. Bodies are sent as plain
text, so browsers send no preflight request. A view restored from the back-forward cache counts as a view.

**Tests.** `scripts/test-tracker.sh`: Chromium and WebKit on this machine, Firefox in the Playwright container, because Firefox builds do
not start on macOS 27.
